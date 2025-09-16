using GhostCall.Services;
using System;
using Microsoft.Maui.Controls;

namespace GhostCall.Views
{
    public partial class LoginPage : ContentPage
    {
        private readonly AuthService _authService;

        public LoginPage(AuthService authService)
        {
            InitializeComponent();
            _authService = authService;
            backgroundView.Drawable = new AuroraDrawable();
        }

        private async void OnLoginClicked(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(EmailEntry.Text) || string.IsNullOrWhiteSpace(PasswordEntry.Text))
            {
                await DisplayAlert("Error", "Please enter both email and password.", "OK");
                return;
            }

            try
            {
                await _authService.LoginAsync(EmailEntry.Text, PasswordEntry.Text);
                Application.Current.MainPage = new AppShell();
            }
            catch (Exception)
            {
                await DisplayAlert("Login Failed", "Invalid email or password.", "OK");
            }
        }

        private async void OnSignUpTapped(object sender, TappedEventArgs e)
        {
            await Shell.Current.GoToAsync(nameof(SignUpPage));
        }
    }
}

