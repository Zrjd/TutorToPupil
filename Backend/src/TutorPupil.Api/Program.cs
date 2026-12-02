using FluentValidation;
using FluentValidation.AspNetCore;
using Microsoft.EntityFrameworkCore;
using Swashbuckle.AspNetCore.Swagger;
using TutorPupil.Application.Services;
using TutorPupil.Application.Validators;
using TutorPupil.Infrastructure.Data;
using TutorPupil.Api.Middleware;
using TutorPupil.Api.Configuration;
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

// 2. JWT конфигурация. Секрет и issuer обязательны, значения по умолчанию нет.
var jwtSection = builder.Configuration.GetSection(JwtOptions.SectionName);
var jwt = jwtSection.Get<JwtOptions>()
    ?? throw new InvalidOperationException("Jwt конфигурация не задана.");

builder.Services.AddOptions<JwtOptions>()
    .Bind(jwtSection)
    .ValidateDataAnnotations()
    .ValidateOnStart();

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
        ValidIssuer = jwt.Issuer,
        ValidAudience = jwt.Issuer,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key))
    };
});

// 3. Контроллеры и авторизация
builder.Services.AddControllers();
builder.Services.AddAuthorization();
builder.Services.AddFluentValidationAutoValidation(); 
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
builder.Services.AddScoped<IDictionaryService, DictionaryRepository>();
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

// Swagger/OpenAPI: JSON доступен всегда, UI — только в Development
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? Array.Empty<string>();
        if (allowedOrigins.Length > 0)
        {
            policy.WithOrigins(allowedOrigins).AllowAnyMethod().AllowAnyHeader();
        }
        else
        {
            policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader();
        }
    });
});

var app = builder.Build();

// Ошибки ловим первыми, чтобы форматировать ответы и Swagger, и контроллеров.
app.UseMiddleware<ExceptionHandlingMiddleware>();

app.UseSwagger();

if (app.Environment.IsDevelopment())
{
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "TutorPupil API v1");
        // Чтобы swagger открывался сразу по корню http://localhost:5000/, раскомментируй:
        // c.RoutePrefix = string.Empty; 
    });
}

// CORS до авторизации: preflight и ответы 401/403 получают заголовки CORS.
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

public partial class Program { }