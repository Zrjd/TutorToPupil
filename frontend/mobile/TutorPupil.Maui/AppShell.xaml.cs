using TutorPupil.Maui.Services;
using TutorPupil.Maui.Views;

namespace TutorPupil.Maui;

public partial class AppShell : Shell
{
    public AppShell()
    {
        InitializeComponent();

        // Detail and editor pages are pushed on top of the current page,
        // so back navigation ("..") works on every platform.
        Routing.RegisterRoute("assignmentdetail", typeof(AssignmentDetailPage));
        Routing.RegisterRoute("submissions", typeof(SubmissionsPage));
        Routing.RegisterRoute("groupdetail", typeof(GroupDetailPage));
        Routing.RegisterRoute("exercisedetail", typeof(ExerciseDetailPage));
        Routing.RegisterRoute("testexercise", typeof(TestExercisePage));
        Routing.RegisterRoute("createexercise", typeof(CreateExercisePage));
        Routing.RegisterRoute("dictionarydetail", typeof(DictionaryDetailPage));
        Routing.RegisterRoute("conversation", typeof(ChatPage));
        Routing.RegisterRoute("forgot-password", typeof(ForgotPasswordPage));
        Routing.RegisterRoute("reset-password", typeof(ResetPasswordPage));
        Routing.RegisterRoute("invite", typeof(InvitePage));

        ApplyRole(AppSession.Role);

#if WINDOWS
        Navigated += OnNavigated;
#endif
    }

#if WINDOWS
    private static void OnNavigated(object? sender, ShellNavigatedEventArgs e) =>
        _ = KittenStatusMonitor.RefreshAsync();
#endif

    /// <summary>Shows only the flyout sections available to the current role.</summary>
    public void ApplyRole(string? role)
    {
        var isTutor = string.Equals(role, "Tutor", StringComparison.OrdinalIgnoreCase);
        var isPupil = string.Equals(role, "Pupil", StringComparison.OrdinalIgnoreCase);
        var isAdmin = string.Equals(role, "Admin", StringComparison.OrdinalIgnoreCase);

        SetVisible(StudentRequestsItem, isTutor);
        SetVisible(MyStudentsItem, isTutor);
        SetVisible(InvitationsItem, isTutor);
        SetVisible(GroupsItem, isTutor);
        SetVisible(ExercisesItem, isTutor);
        SetVisible(DictionaryItem, isTutor);
        SetVisible(LessonsItem, isTutor);

        SetVisible(MyTeachersItem, isPupil);
        SetVisible(ChooseTutorItem, isPupil);
        SetVisible(AssignmentsItem, isPupil);
        SetVisible(PublicExercisesItem, isTutor || isPupil);

        SetVisible(AdminResetsItem, isAdmin);

        SetVisible(ChatItem, isTutor || isPupil);
        SetVisible(ProfileItem, isTutor || isPupil || isAdmin);
        SetVisible(AboutItem, true);
    }

    private static void SetVisible(ShellContent item, bool visible) =>
        Shell.SetFlyoutItemIsVisible(item, visible);
}
