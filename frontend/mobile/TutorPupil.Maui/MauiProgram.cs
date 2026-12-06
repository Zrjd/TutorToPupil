using Microsoft.Extensions.Logging;
using TutorPupil.Client.Services;
using TutorPupil.Maui.Services;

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

        var baseUrl = Operators.GetApiBaseUrl();

        // Single shared HttpClient: the token set by AuthService must reach every API service.
        builder.Services.AddSingleton(_ => new HttpClient { BaseAddress = new Uri(baseUrl) });

        // Auth service (MAUI implementation with SecureStorage)
        builder.Services.AddSingleton(sp => new MauiAuthService(sp.GetRequiredService<HttpClient>(), baseUrl));
        builder.Services.AddSingleton<AuthService>(sp => sp.GetRequiredService<MauiAuthService>());

        // API services
        builder.Services.AddSingleton<ITutorService>(sp => new TutorService(sp.GetRequiredService<HttpClient>(), baseUrl));
        builder.Services.AddSingleton<IPupilService>(sp => new PupilService(sp.GetRequiredService<HttpClient>(), baseUrl));
        builder.Services.AddSingleton<ILessonService>(sp => new LessonService(sp.GetRequiredService<HttpClient>(), baseUrl));
        builder.Services.AddSingleton<IExerciseService>(sp => new ExerciseService(sp.GetRequiredService<HttpClient>(), baseUrl));
        builder.Services.AddSingleton<IGroupService>(sp => new GroupService(sp.GetRequiredService<HttpClient>(), baseUrl));
        builder.Services.AddSingleton<IDictionaryService>(sp => new DictionaryService(sp.GetRequiredService<HttpClient>(), baseUrl));
        builder.Services.AddSingleton<IConversationService>(sp => new ConversationService(sp.GetRequiredService<HttpClient>(), baseUrl));
        builder.Services.AddSingleton<IPupilExerciseService>(sp => new PupilExerciseService(sp.GetRequiredService<HttpClient>(), baseUrl));

        return builder.Build();
    }
}

internal static class Operators
{
    public static string GetApiBaseUrl()
    {
        // Environment variable wins; debugger launch configs and CI can override it.
        var configured = Environment.GetEnvironmentVariable("TUTORPUPIL_API_BASE_URL");
        if (!string.IsNullOrWhiteSpace(configured))
        {
            return configured;
        }

        // 10.0.2.2 is the host machine as seen from the Android emulator.
        return DeviceInfo.Platform == DevicePlatform.Android
            ? "http://10.0.2.2:5555"
            : "http://localhost:5555";
    }
}