using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using TutorPupil.Application.Services;
using TutorPupil.Infrastructure.Data;

namespace TutorPupil.Api.Tests;

public sealed class FakeEmailSender : IEmailSender
{
    public bool ShouldThrow { get; set; }
    public List<(string Email, string Link)> Sent { get; } = new();

    public Task SendPasswordResetAsync(string email, string link, CancellationToken cancellationToken = default)
    {
        if (ShouldThrow)
        {
            throw new InvalidOperationException("smtp down");
        }

        Sent.Add((email, link));
        return Task.CompletedTask;
    }
}

public sealed class ProductionApiFactory : WebApplicationFactory<Program>
{
    private readonly string _databaseName = $"api-prod-tests-{Guid.NewGuid()}";
    public FakeEmailSender EmailSender { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Production");
        builder.UseSetting("Jwt:Key", TestJwt.Key);
        builder.UseSetting("Jwt:Issuer", TestJwt.Issuer);
        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Key"] = TestJwt.Key,
                ["Jwt:Issuer"] = TestJwt.Issuer,
                ["PasswordReset:WebPublicUrl"] = "https://school.example"
            });
        });
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<AppDbContext>();
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
            services.AddDbContext<AppDbContext>(options => options.UseInMemoryDatabase(_databaseName));
            services.RemoveAll<IEmailSender>();
            services.AddSingleton<IEmailSender>(EmailSender);
        });
    }
}

public sealed class AdminBootstrapApiFactory : WebApplicationFactory<Program>
{
    private readonly string _databaseName = $"api-admin-tests-{Guid.NewGuid()}";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("Jwt:Key", TestJwt.Key);
        builder.UseSetting("Jwt:Issuer", TestJwt.Issuer);
        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Key"] = TestJwt.Key,
                ["Jwt:Issuer"] = TestJwt.Issuer,
                ["Admin:Email"] = "bootstrap-admin@example.com",
                ["Admin:Password"] = "AdminSecret1",
                ["Admin:FullName"] = "Bootstrap Admin"
            });
        });
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<AppDbContext>();
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
            services.AddDbContext<AppDbContext>(options => options.UseInMemoryDatabase(_databaseName));
        });
    }
}

public class PasswordResetProductionApiTests : IClassFixture<ProductionApiFactory>
{
    private readonly ProductionApiFactory _factory;

    public PasswordResetProductionApiTests(ProductionApiFactory factory) => _factory = factory;

    private static HttpClient Authed(WebApplicationFactory<Program> factory, string token)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private static async Task RegisterAsync(HttpClient client, string email)
    {
        var response = await client.PostAsJsonAsync("/api/auth/register", new
        {
            email, password = "Secret1", fullName = "Prod User", role = "Pupil"
        });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Forgot_password_production_sends_email_and_never_returns_link()
    {
        var client = _factory.CreateClient();
        const string email = "prod-reset@example.com";
        await RegisterAsync(client, email);

        var forgot = await client.PostAsJsonAsync("/api/auth/forgot-password", new { email });
        Assert.Equal(HttpStatusCode.OK, forgot.StatusCode);
        var payload = await forgot.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Contains("If an account with this email exists", payload.GetProperty("message").GetString()!);
        Assert.Equal(JsonValueKind.Null, payload.GetProperty("devResetLink").ValueKind);

        var sent = Assert.Single(_factory.EmailSender.Sent, s => s.Email == email);
        Assert.StartsWith("https://school.example/reset-password?email=", sent.Link);

        var admin = Authed(_factory, TestJwt.Create("Admin", 1));
        var journalResponse = await admin.GetAsync("/api/admin/password-reset-requests?page=1&pageSize=200");
        Assert.Equal(HttpStatusCode.OK, journalResponse.StatusCode);
        var journalText = await journalResponse.Content.ReadAsStringAsync();
        Assert.DoesNotContain(sent.Link, journalText);
        Assert.DoesNotContain("token=", journalText);

        var journal = JsonSerializer.Deserialize<JsonElement>(journalText);
        var entry = journal.EnumerateArray().First(e => e.GetProperty("email").GetString() == email);
        Assert.Equal("Sent", entry.GetProperty("deliveryStatus").GetString());
        Assert.NotEqual(JsonValueKind.Null, entry.GetProperty("expiresAt").ValueKind);
        Assert.Equal(JsonValueKind.Null, entry.GetProperty("completedAt").ValueKind);
    }

    [Fact]
    public async Task Forgot_password_production_journals_failed_delivery_without_secrets()
    {
        var client = _factory.CreateClient();
        const string email = "prod-failed@example.com";
        await RegisterAsync(client, email);

        _factory.EmailSender.ShouldThrow = true;
        try
        {
            var forgot = await client.PostAsJsonAsync("/api/auth/forgot-password", new { email });
            Assert.Equal(HttpStatusCode.OK, forgot.StatusCode);
            var payload = await forgot.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal(JsonValueKind.Null, payload.GetProperty("devResetLink").ValueKind);
        }
        finally
        {
            _factory.EmailSender.ShouldThrow = false;
        }

        var admin = Authed(_factory, TestJwt.Create("Admin", 1));
        var journal = await admin.GetFromJsonAsync<JsonElement>("/api/admin/password-reset-requests?page=1&pageSize=200");
        var entry = journal.EnumerateArray().First(e => e.GetProperty("email").GetString() == email);
        Assert.Equal("Failed", entry.GetProperty("deliveryStatus").GetString());
        Assert.Equal("InvalidOperationException", entry.GetProperty("failureCode").GetString());
    }
}

public class PasswordResetRateLimitApiTests : IClassFixture<ProductionApiFactory>
{
    private readonly ProductionApiFactory _factory;

    public PasswordResetRateLimitApiTests(ProductionApiFactory factory) => _factory = factory;

    [Fact]
    public async Task Forgot_password_is_rate_limited_per_ip()
    {
        var client = _factory.CreateClient();
        HttpStatusCode? lastStatus = null;
        for (var i = 0; i < 11; i++)
        {
            var response = await client.PostAsJsonAsync("/api/auth/forgot-password", new
            {
                email = $"rate-limit-{i}@example.com"
            });
            lastStatus = response.StatusCode;
            if (i < 10)
            {
                Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            }
        }

        Assert.Equal(HttpStatusCode.TooManyRequests, lastStatus);
    }
}

public class AdminBootstrapApiTests : IClassFixture<AdminBootstrapApiFactory>
{
    private readonly AdminBootstrapApiFactory _factory;

    public AdminBootstrapApiTests(AdminBootstrapApiFactory factory) => _factory = factory;

    [Fact]
    public async Task First_admin_is_bootstrapped_from_configuration()
    {
        var client = _factory.CreateClient();
        var login = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email = "bootstrap-admin@example.com",
            password = "AdminSecret1"
        });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var payload = await login.Content.ReadFromJsonAsync<JsonElement>();
        var token = payload.GetProperty("token").GetString()!;

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var me = await client.GetFromJsonAsync<JsonElement>("/api/auth/me");
        Assert.Equal("Admin", me.GetProperty("role").GetString());
        Assert.Equal("Bootstrap Admin", me.GetProperty("fullName").GetString());

        var journal = await client.GetAsync("/api/admin/password-reset-requests");
        Assert.Equal(HttpStatusCode.OK, journal.StatusCode);
    }
}
