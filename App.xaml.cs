using GhostCall.ViewModels;

public partial class App : Application
{
    public App()
    {
        InitializeComponent();

        var mainViewModel = new MainViewModel();
        MainPage = new NavigationPage(new GhostCall.MainPage(mainViewModel));
    }
}