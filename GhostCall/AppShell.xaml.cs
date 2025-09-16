using GhostCall.Views;

namespace GhostCall;

public partial class AppShell : Shell
{
    public AppShell()
    {
        InitializeComponent();

        // Register the route for the SignUpPage so we can navigate to it
        Routing.RegisterRoute(nameof(SignUpPage), typeof(SignUpPage));
    }
}