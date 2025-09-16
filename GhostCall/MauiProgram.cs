using CommunityToolkit.Maui;
using GhostCall.Converters;
using GhostCall.Services;
using GhostCall.ViewModels;
using GhostCall.Views;

namespace GhostCall
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .UseMauiCommunityToolkit()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                    fonts.AddFont("Inter-Regular.ttf", "Inter");
                });

            // Register Services
            builder.Services.AddSingleton<AuthService>();
            builder.Services.AddSingleton<GeminiService>();
            builder.Services.AddSingleton<AnalysisService>();
            builder.Services.AddSingleton<EmailJsService>();

            // Register ViewModel and Pages
            builder.Services.AddSingleton<MainViewModel>();
            builder.Services.AddSingleton<LeadsPage>();
            builder.Services.AddSingleton<DraftsPage>();
            builder.Services.AddSingleton<SentPage>();
            builder.Services.AddSingleton<LoginPage>();
            builder.Services.AddSingleton<SignUpPage>();

            // Register Core App Shell
            builder.Services.AddSingleton<AppShell>();
            builder.Services.AddSingleton<App>();

            // Register Converters
            builder.Services.AddTransient<InverseBoolConverter>();

            return builder.Build();
        }
    }
}

