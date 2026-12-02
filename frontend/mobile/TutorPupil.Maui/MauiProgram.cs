using Microsoft.Extensions.Logging;
using TutorPupil.Client.Services;

namespace TutorPupil.Maui;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
            });

        builder.Services.AddMauiBlazorWebView();

#if DEBUG
        builder.Services.AddBlazorWebViewDeveloperTools();
#endif

        var baseUrl = Operators.GetApiBaseUrl();

        // HTTP client for API
        builder.Services.AddHttpClient("TutorPupilApi", client =>
        {
            client.BaseAddress = new Uri(baseUrl);
        });
        builder.Services.AddScoped(sp => sp.GetRequiredService<IHttpClientFactory>().CreateClient("TutorPupilApi"));

        // Auth service (MAUI implementation with SecureStorage)
        builder.Services.AddScoped<MauiAuthService>();
        builder.Services.AddScoped<AuthService>(sp => sp.GetRequiredService<MauiAuthService>());

        // API services
        builder.Services.AddScoped<ITutorService, TutorService>();
        builder.Services.AddScoped<IPupilService, PupilService>();
        builder.Services.AddScoped<ILessonService, LessonService>();
        builder.Services.AddScoped<IExerciseService, ExerciseService>();
        builder.Services.AddScoped<IGroupService, GroupService>();
        builder.Services.AddScoped<IDictionaryService, DictionaryService>();
        builder.Services.AddScoped<IConversationService, ConversationService>();
        builder.Services.AddScoped<IPupilExerciseService, PupilExerciseService>();

        return builder.Build();
    }
}

internal static class Operators
{
    public static string GetApiBaseUrl()
    {
        // Default to localhost for emulator/simulator; can be overridden via AppCenter/Env
        return Environment.GetEnvironmentVariable("TUTORPUPIL_API_BASE_URL") ?? "http://10.0.2.2:5000";
    }
}