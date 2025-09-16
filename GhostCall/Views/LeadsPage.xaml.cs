using GhostCall.ViewModels;
using Microsoft.Maui.Graphics;
using System;
using Microsoft.Maui.Controls;

namespace GhostCall.Views
{
    public partial class LeadsPage : ContentPage
    {
        private readonly MainViewModel _viewModel;

        public LeadsPage(MainViewModel vm)
        {
            InitializeComponent();
            _viewModel = vm;
            BindingContext = _viewModel;
            backgroundView.Drawable = new AuroraDrawable();

            var timer = new System.Timers.Timer(33); // ~30 fps
            timer.Elapsed += (s, e) => Dispatcher.Dispatch(() => backgroundView.Invalidate());
            timer.Start();
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            // Refreshes the visibility of the action buttons when switching to this tab
            _viewModel.UpdateSelectionState();
        }

        private async void OnWebsiteTapped(object sender, TappedEventArgs e)
        {
            if (e.Parameter is string url && Uri.TryCreate(url, UriKind.Absolute, out var uri))
            {
                try
                {
                    await Launcher.OpenAsync(uri);
                }
                catch (Exception ex)
                {
                    // Log or display an error if the URL can't be opened
                    System.Diagnostics.Debug.WriteLine($"Could not open URL: {ex.Message}");
                }
            }
        }
    }

    // This class draws the animated background effect
    public class AuroraDrawable : IDrawable
    {
        private float _time = 0;
        public void Draw(ICanvas canvas, RectF dirtyRect)
        {
            _time += 0.005f;
            canvas.FillColor = Color.FromArgb("#f0f2f5");
            canvas.FillRectangle(dirtyRect);
            canvas.SaveState();
            canvas.SetShadow(new SizeF(0, 0), 100, Colors.Black);

            // Orb 1
            var x1 = dirtyRect.Width * (0.5f + 0.6f * (float)Math.Sin(_time));
            var y1 = dirtyRect.Height * (0.5f + 0.6f * (float)Math.Cos(_time * 0.8f));
            var orb1 = new LinearGradientPaint { StartColor = Color.FromRgba(255, 255, 255, 0.8 * 255), EndColor = Color.FromRgba(220, 230, 255, 0.6 * 255) };
            canvas.SetFillPaint(orb1, RectF.Zero);
            canvas.FillCircle(x1, y1, 200);

            // Orb 2
            var x2 = dirtyRect.Width * (0.5f + 0.6f * (float)Math.Cos(_time * 0.6f));
            var y2 = dirtyRect.Height * (0.5f + 0.6f * (float)Math.Sin(_time * 1.2f));
            var orb2 = new LinearGradientPaint { StartColor = Color.FromRgba(230, 240, 255, 0.6 * 255), EndColor = Color.FromRgba(255, 255, 255, 0.8 * 255) };
            canvas.SetFillPaint(orb2, RectF.Zero);
            canvas.FillCircle(x2, y2, 250);

            canvas.RestoreState();
        }
    }
}

