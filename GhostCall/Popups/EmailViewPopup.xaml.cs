using CommunityToolkit.Maui.Views;

namespace GhostCall.Popups
{
    public partial class EmailViewPopup : Popup
    {
        public EmailViewPopup(string subject, string body)
        {
            InitializeComponent();
            SubjectLabel.Text = subject ?? "No Subject";
            BodyLabel.Text = body ?? "No Body Content";
        }

        private void CloseButton_Clicked(object sender, System.EventArgs e)
        {
            Close();
        }
    }
}
