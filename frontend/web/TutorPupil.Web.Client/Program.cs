using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using TutorPupil.Client.Services;
using TutorPupil.Web.Client;
using TutorPupil.Web.Client.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

var apiUrl = builder.Configuration["ApiBaseUrl"] ?? builder.HostEnvironment.BaseAddress;

builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri(apiUrl) });

builder.Services.AddScoped(sp => new BlazorAuthService(
    sp.GetRequiredService<HttpClient>(),
    apiUrl,
    sp.GetRequiredService<Microsoft.JSInterop.IJSRuntime>()));
builder.Services.AddScoped<AuthService>(sp => sp.GetRequiredService<BlazorAuthService>());
builder.Services.AddScoped<ITutorService>(sp => new TutorService(sp.GetRequiredService<HttpClient>(), apiUrl));
builder.Services.AddScoped<IPupilService>(sp => new PupilService(sp.GetRequiredService<HttpClient>(), apiUrl));
builder.Services.AddScoped<ILessonService>(sp => new LessonService(sp.GetRequiredService<HttpClient>(), apiUrl));
builder.Services.AddScoped<IExerciseService>(sp => new ExerciseService(sp.GetRequiredService<HttpClient>(), apiUrl));
builder.Services.AddScoped<IMediaFileService>(sp => new MediaFileService(sp.GetRequiredService<HttpClient>(), apiUrl));
builder.Services.AddScoped<IGroupService>(sp => new GroupService(sp.GetRequiredService<HttpClient>(), apiUrl));
builder.Services.AddScoped<IDictionaryService>(sp => new DictionaryService(sp.GetRequiredService<HttpClient>(), apiUrl));
builder.Services.AddScoped<IConversationService>(sp => new ConversationService(sp.GetRequiredService<HttpClient>(), apiUrl));
builder.Services.AddScoped<IPupilExerciseService>(sp => new PupilExerciseService(sp.GetRequiredService<HttpClient>(), apiUrl));
builder.Services.AddScoped<ITutorProfileService>(sp => new TutorProfileService(sp.GetRequiredService<HttpClient>(), apiUrl));
builder.Services.AddScoped<ITutorCatalogService>(sp => new TutorCatalogService(sp.GetRequiredService<HttpClient>(), apiUrl));
builder.Services.AddScoped<ITutorInviteService>(sp => new TutorInviteService(sp.GetRequiredService<HttpClient>(), apiUrl));
builder.Services.AddScoped<IStudentRequestService>(sp => new StudentRequestService(sp.GetRequiredService<HttpClient>(), apiUrl));
builder.Services.AddScoped<ITutorAssignmentService>(sp => new TutorAssignmentService(sp.GetRequiredService<HttpClient>(), apiUrl));
builder.Services.AddScoped<IPasswordResetAdminService>(sp => new PasswordResetAdminService(sp.GetRequiredService<HttpClient>(), apiUrl));
builder.Services.AddScoped<CurrentUserState>();
builder.Services.AddScoped<KittenStatusService>();

var host = builder.Build();
await WebLocale.InitializeAsync(host.Services.GetRequiredService<Microsoft.JSInterop.IJSRuntime>());
await host.RunAsync();
