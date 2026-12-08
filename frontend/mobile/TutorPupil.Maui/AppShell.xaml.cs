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
        Routing.RegisterRoute("createexercise", typeof(CreateExercisePage));
        Routing.RegisterRoute("dictionarydetail", typeof(DictionaryDetailPage));
    }
}
