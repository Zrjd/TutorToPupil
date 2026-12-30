using TutorPupil.Client.Contracts;
using TutorPupil.Client.Contracts.DTO;
using TutorPupil.Client.Localization;
using TutorPupil.Client.Services;

namespace TutorPupil.Client.Tests;

public class ApiClientNetworkTests : IDisposable
{
    public void Dispose() => I18n.SetLanguage("en");

    [Theory]
    [InlineData("ru", "Не удалось подключиться к серверу. Проверьте соединение и попробуйте ещё раз.")]
    [InlineData("en", "Could not connect to the server. Check your connection and try again.")]
    public async Task Get_returns_localized_network_failure(string language, string expected)
    {
        I18n.SetLanguage(language);
        var client = new StubApiClient(new ThrowingHandler());

        var result = await client.FetchAsync();

        Assert.False(result.IsSuccess);
        Assert.Equal(ServiceErrorKind.Network, result.Error);
        Assert.Equal(expected, result.Detail);
    }

    [Fact]
    public async Task Delete_returns_localized_network_failure()
    {
        I18n.SetLanguage("ru");
        var client = new StubApiClient(new ThrowingHandler());

        var result = await client.RemoveAsync();

        Assert.False(result.IsSuccess);
        Assert.Equal(ServiceErrorKind.Network, result.Error);
        Assert.Equal("Не удалось подключиться к серверу. Проверьте соединение и попробуйте ещё раз.", result.Detail);
    }

    [Fact]
    public async Task Platform_specific_transport_exception_is_localized()
    {
        I18n.SetLanguage("ru");
        var client = new StubApiClient(new ThrowingHandler(new InvalidOperationException("Failed to connect to /10.0.2.2:5055")));

        var result = await client.FetchAsync();

        Assert.Equal(ServiceErrorKind.Network, result.Error);
        Assert.Equal("Не удалось подключиться к серверу. Проверьте соединение и попробуйте ещё раз.", result.Detail);
    }

    [Fact]
    public async Task Caller_cancellation_is_not_turned_into_network_failure()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        var client = new StubApiClient(new ThrowingHandler());

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => client.FetchAsync(cts.Token));
    }

    [Fact]
    public void Active_tutor_levels_are_joined_for_display()
    {
        var tutor = new ActiveTutorDto(1, "Tutor", "Bio", new[] { "A2", "B1" }, 10);

        Assert.Equal("A2, B1", tutor.LevelsText);
    }

    private sealed class StubApiClient : ApiClient
    {
        public StubApiClient(HttpMessageHandler handler)
            : base(new HttpClient(handler), "http://localhost/")
        {
        }

        public Task<ServiceResult<List<string>>> FetchAsync(CancellationToken ct = default) =>
            GetAsync<List<string>>("api/test", ct);

        public Task<ServiceResult> RemoveAsync(CancellationToken ct = default) =>
            DeleteAsync("api/test", ct);
    }

    private sealed class ThrowingHandler : HttpMessageHandler
    {
        private readonly Exception _exception;

        public ThrowingHandler()
            : this(new HttpRequestException("Connection failure"))
        {
        }

        public ThrowingHandler(Exception exception) => _exception = exception;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromException<HttpResponseMessage>(_exception);
    }
}
