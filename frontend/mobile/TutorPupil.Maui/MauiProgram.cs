using Microsoft.Extensions.Logging;
using TutorPupil.Client.Services;
using TutorPupil.Maui.Services;
using TutorPupil.Maui.ViewModels;

namespace TutorPupil.Maui;

public static class MauiProgram
{
    public static IServiceProvider Services { get; private set; } = null!;

    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>();

#if ANDROID
        // The auth screens draw their own rounded field border, so remove the
        // platform underline only from entries marked with StyleId="AuthEntry".
        Microsoft.Maui.Handlers.EntryHandler.Mapper.AppendToMapping(
            "AuthEntryBorderless",
            (handler, view) =>
            {
                if ((view as Microsoft.Maui.Controls.Element)?.StyleId == "AuthEntry")
                {
                    handler.PlatformView.BackgroundTintList =
                        Android.Content.Res.ColorStateList.ValueOf(Android.Graphics.Color.Transparent);
                }
            });
#endif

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
        builder.Services.AddSingleton<IMediaFileService>(sp => new MediaFileService(sp.GetRequiredService<HttpClient>(), baseUrl));
        builder.Services.AddSingleton<IGroupService>(sp => new GroupService(sp.GetRequiredService<HttpClient>(), baseUrl));
        builder.Services.AddSingleton<IDictionaryService>(sp => new DictionaryService(sp.GetRequiredService<HttpClient>(), baseUrl));
        builder.Services.AddSingleton<IConversationService>(sp => new ConversationService(sp.GetRequiredService<HttpClient>(), baseUrl));
        builder.Services.AddSingleton<IPupilExerciseService>(sp => new PupilExerciseService(sp.GetRequiredService<HttpClient>(), baseUrl));
        builder.Services.AddSingleton<ITutorProfileService>(sp => new TutorProfileService(sp.GetRequiredService<HttpClient>(), baseUrl));
        builder.Services.AddSingleton<ITutorCatalogService>(sp => new TutorCatalogService(sp.GetRequiredService<HttpClient>(), baseUrl));
        builder.Services.AddSingleton<ITutorInviteService>(sp => new TutorInviteService(sp.GetRequiredService<HttpClient>(), baseUrl));
        builder.Services.AddSingleton<IStudentRequestService>(sp => new StudentRequestService(sp.GetRequiredService<HttpClient>(), baseUrl));
        builder.Services.AddSingleton<ITutorAssignmentService>(sp => new TutorAssignmentService(sp.GetRequiredService<HttpClient>(), baseUrl));
        builder.Services.AddSingleton<IPasswordResetAdminService>(sp => new PasswordResetAdminService(sp.GetRequiredService<HttpClient>(), baseUrl));

        // ViewModels with dependencies are resolved via DI (not by XAML parameterless ctor).
        builder.Services.AddTransient<LoginViewModel>();
        builder.Services.AddTransient<RegisterViewModel>();
        builder.Services.AddTransient<AssignmentDetailViewModel>();
        builder.Services.AddTransient<AssignmentsViewModel>();
        builder.Services.AddTransient<ChatViewModel>();
        builder.Services.AddTransient<CreateExerciseViewModel>();
        builder.Services.AddTransient<DictionaryDetailViewModel>();
        builder.Services.AddTransient<DictionaryViewModel>();
        builder.Services.AddTransient<ExerciseDetailViewModel>();
        builder.Services.AddTransient<TestExerciseViewModel>();
        builder.Services.AddTransient<ExercisesViewModel>();
        builder.Services.AddTransient<GroupDetailViewModel>();
        builder.Services.AddTransient<GroupsViewModel>();
        builder.Services.AddTransient<LessonsViewModel>();
        builder.Services.AddTransient<ProfileViewModel>();
        builder.Services.AddTransient<PublicExercisesViewModel>();
        builder.Services.AddTransient<SubmissionsViewModel>();
        builder.Services.AddTransient<StudentRequestsViewModel>();
        builder.Services.AddTransient<MyStudentsViewModel>();
        builder.Services.AddTransient<InvitationsViewModel>();
        builder.Services.AddTransient<InviteViewModel>();
        builder.Services.AddTransient<ChooseTutorViewModel>();
        builder.Services.AddTransient<MyTeachersViewModel>();
        builder.Services.AddTransient<ForgotPasswordViewModel>();
        builder.Services.AddTransient<ResetPasswordViewModel>();
        builder.Services.AddTransient<AdminPasswordResetsViewModel>();

        var app = builder.Build();
        Services = app.Services;
        return app;
    }
}

internal static class Operators
{
    // LAN address of the development machine for physical Android devices.
    private const string AndroidLanApiBaseUrl = "http://192.168.3.23:5055";

    public static string GetApiBaseUrl()
    {
        // Environment variable wins; debugger launch configs and CI can override it.
        var configured = Environment.GetEnvironmentVariable("TUTORPUPIL_API_BASE_URL");
        if (!string.IsNullOrWhiteSpace(configured))
        {
            return configured;
        }

        if (DeviceInfo.Platform != DevicePlatform.Android)
        {
            return "http://localhost:5055";
        }

        // 10.0.2.2 is the host machine as seen from the Android emulator.
        // A physical device reaches the host by its LAN address.
        return DeviceInfo.DeviceType == DeviceType.Virtual
            ? "http://10.0.2.2:5055"
            : AndroidLanApiBaseUrl;
    }
}