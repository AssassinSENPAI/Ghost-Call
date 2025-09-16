using GhostCall.Services;
using GhostCall.Views;

namespace GhostCall
{
    public partial class App : Application
    {
        public App(AuthService authService)
        {
            InitializeComponent();

            // Check if user is logged in via Firebase
            if (authService.IsLoggedIn())
            {
                // If yes, go straight to the main app
                MainPage = new AppShell();
            }
            else
            {
                // If no, show the login page
                MainPage = new LoginPage(authService);
            }
        }
    }
}