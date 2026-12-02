using FluentValidation;
using FluentValidation.AspNetCore;
using Microsoft.EntityFrameworkCore;
using Swashbuckle.AspNetCore.Swagger;
using TutorPupil.Application.Services;
using TutorPupil.Application.Validators;
using TutorPupil.Infrastructure.Data;
using TutorPupil.Api.Middleware;
using TutorPupil.Infrastructure.Entities;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using System.Text;


var builder = WebApplication.CreateBuilder(args);


// 1. Identity (пользователи и роли)
builder.Services.AddIdentity<UserEntity, IdentityRole<int>>(options =>
{
    options.Password.RequireDigit = false;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequiredLength = 6;
})
.AddEntityFrameworkStores<AppDbContext>()
.AddDefaultTokenProviders();

// 2. JWT конфигурация
var jwtKey = builder.Configuration["Jwt:Key"] ?? "YourSuperSecretKeyThatShouldBeAtLeast32CharactersLong!";
var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "TutorPupilApi";

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = jwtIssuer,
        ValidAudience = jwtIssuer,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
    };
});

// 3. Контроллеры и авторизация
builder.Services.AddControllers();
builder.Services.AddAuthorization();
builder.Services.AddFluentValidationAutoValidation(); 
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddValidatorsFromAssemblyContaining<CreateTutorRequestValidator>();


// Инфраструктура
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

// Регистрация сервисов
builder.Services.AddScoped<ITutorService, TutorRepository>();
builder.Services.AddScoped<IPupilService, PupilRepository>();
builder.Services.AddScoped<ILessonService, LessonRepository>();
builder.Services.AddScoped<IExerciseService, ExerciseRepository>();
builder.Services.AddScoped<IPupilExerciseService, PupilExerciseRepository>();
builder.Services.AddScoped<IAssignmentService, AssignmentRepository>();
builder.Services.AddScoped<IConversationService, ConversationRepository>();
builder.Services.AddScoped<IGapFillAnswerService, GapFillAnswerRepository>();
builder.Services.AddScoped<IGapFillBlankService, GapFillBlankRepository>();
builder.Services.AddScoped<IGapFillItemService, GapFillItemRepository>();
builder.Services.AddScoped<IGroupService, GroupRepository>();
builder.Services.AddScoped<IMediaFileService, MediaFileRepository>();
builder.Services.AddScoped<ISentenceBuildAnswerService, SentenceBuildAnswerRepository>();
builder.Services.AddScoped<ISentenceBuildItemService, SentenceBuildItemRepository>();
builder.Services.AddScoped<ISentenceBuildWordService, SentenceBuildWordRepository>();
builder.Services.AddScoped<ISubmissionService, SubmissionRepository>();
builder.Services.AddScoped<IUserService, UserRepository>();
builder.Services.AddScoped<IVocabularyAnswerService, VocabularyAnswerRepository>();
builder.Services.AddScoped<IVocabularyItemService, VocabularyItemRepository>();

// Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

var app = builder.Build();

app.UseAuthentication(); // <-- ДО Authorization
app.UseAuthorization();

// 1. Swagger включаем всегда (для MVP это нормально)
app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "TutorPupil API v1");
    // Чтобы swagger открывался сразу по корню http://localhost:5000/, раскомментируй:
    // c.RoutePrefix = string.Empty; 
});

/* if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    
    // Проверяем, есть ли неприменённые миграции
    var pendingMigrations = await db.Database.GetPendingMigrationsAsync();
    if (pendingMigrations.Any())
    {
        Console.WriteLine($"⚠️ Есть {pendingMigrations.Count()} неприменённых миграций:");
        foreach (var migration in pendingMigrations)
        {
            Console.WriteLine($"  - {migration}");
        }
        Console.WriteLine("Примените их через: dotnet ef database update");
    }
    else
    {
        Console.WriteLine("✅ Все миграции применены.");
    }
} */
// 2. ГЛОБАЛЬНЫЙ ОБРАБОТЧИК ОШИБОК (Ставим ПЕРЕД Cors и Controllers)
app.UseMiddleware<ExceptionHandlingMiddleware>();
// 3. Middleware (порядок важен!)
app.UseCors();
app.MapControllers();

app.Run();

public partial class Program { }