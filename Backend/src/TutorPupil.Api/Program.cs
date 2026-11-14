using FluentValidation;
using FluentValidation.AspNetCore;
using Microsoft.EntityFrameworkCore;
using Swashbuckle.AspNetCore.Swagger;
using TutorPupil.Application.Services;
using TutorPupil.Infrastructure.Data;
using TutorPupil.Api.Middleware;
using TutorPupil.Api.Validators;

var builder = WebApplication.CreateBuilder(args);


builder.Services.AddControllers();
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
// 1. Swagger включаем всегда (для MVP это нормально)
app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "TutorPupil API v1");
    // Чтобы swagger открывался сразу по корню http://localhost:5000/, раскомментируй:
    // c.RoutePrefix = string.Empty; 
});

// 2. Инициализация БД должна происходить ВСЕГДА при старте контейнера
// Иначе в "Production" таблицы не создадутся и приложение упадёт
try
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    
    // EnsureCreated создаст таблицы, если их нет. 
    // В будущем заменим на db.Database.Migrate() для нормальных миграций.
    db.Database.EnsureCreated(); 
    Console.WriteLine("✅ База данных проверена/создана.");
}
catch (Exception ex)
{
    Console.WriteLine($"❌ Ошибка инициализации БД: {ex.Message}");
}
// 2. ГЛОБАЛЬНЫЙ ОБРАБОТЧИК ОШИБОК (Ставим ПЕРЕД Cors и Controllers)
app.UseMiddleware<ExceptionHandlingMiddleware>();
// 3. Middleware (порядок важен!)
app.UseCors();
app.MapControllers();

app.Run();