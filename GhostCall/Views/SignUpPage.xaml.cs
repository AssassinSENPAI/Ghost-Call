using GhostCall.Models;
using GhostCall.Services;
using System;
using Microsoft.Maui.Controls;

namespace GhostCall.Views
{
    public partial class SignUpPage : ContentPage
    {
        private readonly AuthService _authService;

        public SignUpPage(AuthService authService)
        {
            InitializeComponent();
            _authService = authService;
            backgroundView.Drawable = new AuroraDrawable();
        }

        private async void OnSignUpClicked(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(NameEntry.Text) ||
                string.IsNullOrWhiteSpace(BusinessNameEntry.Text) ||
                string.IsNullOrWhiteSpace(DescriptionEditor.Text) ||
                string.IsNullOrWhiteSpace(CtaEntry.Text) ||
                string.IsNullOrWhiteSpace(EmailEntry.Text) ||
                string.IsNullOrWhiteSpace(PasswordEntry.Text))
            {
                await DisplayAlert("Error", "Please fill out all fields.", "OK");
                return;
            }

            var newUser = new UserProfile
            {
                Name = NameEntry.Text,
                BusinessName = BusinessNameEntry.Text,
                BusinessDescription = DescriptionEditor.Text,
                DesiredCta = CtaEntry.Text,
                Email = EmailEntry.Text,
            };

            try
            {
                // FIX: Correctly call SignUpAsync with two arguments
                await _authService.SignUpAsync(newUser, PasswordEntry.Text);
                Application.Current.MainPage = new AppShell();
            }
            catch (Exception ex)
            {
                await DisplayAlert("Sign Up Failed", ex.Message, "OK");
            }
        }

        private async void OnSignInTapped(object sender, TappedEventArgs e)
        {
            await Shell.Current.GoToAsync("..");
        }
    }
}

