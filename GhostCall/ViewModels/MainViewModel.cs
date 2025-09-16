using System.ComponentModel;
using System.Threading.Tasks;
using System.Windows.Input;
using GhostCall.Models;
using GhostCall.Services;
using System.Linq;
using System;
using System.Runtime.CompilerServices;
using System.Collections.Generic;
using Microsoft.Maui.Graphics;
using System.Collections.ObjectModel;
using System.Net.Http;
using GhostCall.Views;
using Plugin.Firebase.Firestore;

namespace GhostCall.ViewModels
{
    public class MainViewModel : INotifyPropertyChanged
    {
        // Services
        private readonly GeminiService _geminiService;
        private readonly AnalysisService _analysisService;
        private readonly EmailJsService _emailJsService;
        private readonly AuthService _authService;
        private readonly FirestoreService _firestoreService;
        private readonly HttpClient _httpClient = new();
        private IListenerRegistration _leadsListener;

        // Data Collections
        public ObservableCollection<Lead> AllLeads { get; } = new();
        public ObservableCollection<Lead> LeadsToDisplay { get; } = new();
        public ObservableCollection<Lead> DraftsToDisplay { get; } = new();
        public ObservableCollection<Lead> SentToDisplay { get; } = new();

        // User Profile
        public UserProfile CurrentUser { get; private set; }

        // UI State Properties
        private string _searchGoal = "";
        public string SearchGoal { get => _searchGoal; set => SetProperty(ref _searchGoal, value); }

        private string _location = "";
        public string Location { get => _location; set => SetProperty(ref _location, value); }

        private bool _isBusy;
        public bool IsBusy { get => _isBusy; set => SetProperty(ref _isBusy, value); }

        private bool _areAnyLeadsSelected;
        public bool AreAnyLeadsSelected { get => _areAnyLeadsSelected; set => SetProperty(ref _areAnyLeadsSelected, value); }

        private bool _areAnyDraftsSelected;
        public bool AreAnyDraftsSelected { get => _areAnyDraftsSelected; set => SetProperty(ref _areAnyDraftsSelected, value); }

        private bool _selectAllLeadsIsChecked;
        public bool SelectAllLeadsIsChecked { get => _selectAllLeadsIsChecked; set { SetProperty(ref _selectAllLeadsIsChecked, value); ToggleSelectAllLeads(); } }

        private bool _selectAllDraftsIsChecked;
        public bool SelectAllDraftsIsChecked { get => _selectAllDraftsIsChecked; set { SetProperty(ref _selectAllDraftsIsChecked, value); ToggleSelectAllDrafts(); } }

        private string _activityLog = "";
        public string ActivityLog { get => _activityLog; set => SetProperty(ref _activityLog, value); }
        public bool HasActivityLog => !string.IsNullOrWhiteSpace(ActivityLog);

        // Commands
        public ICommand FindLeadsCommand { get; }
        public ICommand AnalyzeLeadsCommand { get; }
        public ICommand DraftEmailsCommand { get; }
        public ICommand SendEmailsCommand { get; }
        public ICommand ExpandEmailCommand { get; }
        public ICommand SendIndividualEmailCommand { get; }
        public ICommand LogoutCommand { get; }

        public MainViewModel(GeminiService gemini, AnalysisService analysis, EmailJsService email, AuthService authService, FirestoreService firestoreService)
        {
            _geminiService = gemini;
            _analysisService = analysis;
            _emailJsService = email;
            _authService = authService;
            _firestoreService = firestoreService;

            CurrentUser = _authService.CurrentUser;

            FindLeadsCommand = new Command(async () => await FindLeadsAsync());
            AnalyzeLeadsCommand = new Command(async () => await AnalyzeLeadsAsync());
            DraftEmailsCommand = new Command(async () => await BatchDraftEmailsAsync());
            SendEmailsCommand = new Command(async () => await BatchSendEmailsAsync());
            ExpandEmailCommand = new Command<Lead>(ExpandEmail);
            SendIndividualEmailCommand = new Command<Lead>(async (lead) => await SendIndividualEmailAsync(lead));
            LogoutCommand = new Command(Logout);

            // Listen for real-time lead updates from Firebase
            if (_authService.IsLoggedIn())
            {
                _leadsListener = _firestoreService.ListenForLeads(CurrentUser.UserId, (updatedLeads) =>
                {
                    AllLeads.Clear();
                    foreach (var lead in updatedLeads)
                    {
                        AllLeads.Add(lead);
                    }
                    RefreshFilteredViews();
                });
            }
        }

        public void UpdateSelectionState()
        {
            AreAnyLeadsSelected = LeadsToDisplay.Any(l => l.IsSelected);
            AreAnyDraftsSelected = DraftsToDisplay.Any(l => l.IsSelected);
        }

        private void ToggleSelectAllLeads()
        {
            foreach (var lead in LeadsToDisplay) { lead.IsSelected = SelectAllLeadsIsChecked; }
            UpdateSelectionState();
        }

        private void ToggleSelectAllDrafts()
        {
            foreach (var lead in DraftsToDisplay) { lead.IsSelected = SelectAllDraftsIsChecked; }
            UpdateSelectionState();
        }

        private void RefreshFilteredViews()
        {
            LeadsToDisplay.Clear();
            DraftsToDisplay.Clear();
            SentToDisplay.Clear();

            var sortedLeads = AllLeads.OrderByDescending(l => l.Score).ThenBy(l => l.CreatedAt).ToList();
            foreach (var lead in sortedLeads)
            {
                if (lead.IsContacted) SentToDisplay.Add(lead);
                else if (lead.IsDrafted) DraftsToDisplay.Add(lead);
                else LeadsToDisplay.Add(lead);
            }
            UpdateSelectionState();
        }

        private void ExpandEmail(Lead lead)
        {
            if (lead != null) { lead.IsExpanded = !lead.IsExpanded; }
        }

        private void AddLog(string message)
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                ActivityLog += $"{message}\n";
                OnPropertyChanged(nameof(ActivityLog));
                OnPropertyChanged(nameof(HasActivityLog));
            });
        }

        private void Logout()
        {
            _authService.Logout();
            _leadsListener?.Remove(); // Stop listening to the database
            Application.Current.MainPage = new LoginPage(_authService);
        }

        private async Task FindLeadsAsync()
        {
            if (IsBusy) return;
            ActivityLog = "";
            IsBusy = true;
            UpdateSelectionState();
            try
            {
                AddLog($"Starting search for: '{SearchGoal}' in '{Location}'...");
                var foundLeads = await _geminiService.FindBusinessesAsync(Location, SearchGoal);
                AddLog($"Found {foundLeads?.Count ?? 0} potential leads. Filtering the best ones for you...");
                var validLeads = await ValidateAndFilterLeadsAsync(foundLeads);
                AddLog($"Finished filtering. Added {validLeads.Count} new leads to your list.");

                foreach (var lead in validLeads)
                {
                    lead.SearchGoal = this.SearchGoal; // Stamp the lead
                }
                await _firestoreService.AddLeadsAsync(validLeads, CurrentUser.UserId);
            }
            catch (Exception ex) { AddLog($"An unexpected error occurred: {ex.Message}"); }
            finally { IsBusy = false; }
        }

        private async Task<List<Lead>> ValidateAndFilterLeadsAsync(List<Lead> leads)
        {
            var validatedLeads = new List<Lead>();
            if (leads == null || !leads.Any()) return validatedLeads;
            var validationTasks = leads.Select(async lead =>
            {
                if (string.IsNullOrWhiteSpace(lead.Name) || string.IsNullOrWhiteSpace(lead.WebsiteUrl) || lead.WebsiteUrl == "Not Found") return null;
                try
                {
                    var request = new HttpRequestMessage(HttpMethod.Head, lead.WebsiteUrl);
                    using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
                    var response = await _httpClient.SendAsync(request, cts.Token);
                    return response.IsSuccessStatusCode ? lead : null;
                }
                catch { return null; }
            });
            var results = await Task.WhenAll(validationTasks);
            return results.Where(l => l != null).ToList();
        }

        private async Task AnalyzeLeadsAsync()
        {
            var selectedLeads = LeadsToDisplay.Where(l => l.IsSelected).ToList();
            if (!selectedLeads.Any()) return;
            IsBusy = true;
            AddLog($"Analyzing {selectedLeads.Count} selected leads...");
            var analysisTasks = selectedLeads.Select(async lead =>
            {
                await _analysisService.AnalyzeAndScoreLeadAsync(lead);
                await _firestoreService.UpdateLeadAsync(lead, CurrentUser.UserId);
            });
            await Task.WhenAll(analysisTasks);
            IsBusy = false;
            AddLog("Analysis complete!");
        }

        private async Task BatchDraftEmailsAsync()
        {
            var selectedLeads = LeadsToDisplay.Where(l => l.IsSelected).ToList();
            if (!selectedLeads.Any()) return;
            IsBusy = true;
            AddLog($"Preparing {selectedLeads.Count} personalized email drafts...");
            foreach (var lead in selectedLeads)
            {
                var (subject, body) = await _geminiService.DraftEmailAsync(lead, CurrentUser);
                lead.DraftSubject = subject;
                lead.DraftBody = body;
                lead.IsDrafted = true;
                lead.IsSelected = false;
                await _firestoreService.UpdateLeadAsync(lead, CurrentUser.UserId);
            }
            IsBusy = false;
            AddLog("Drafts are ready in the 'Drafts' tab.");
        }

        private async Task BatchSendEmailsAsync()
        {
            var selectedDrafts = DraftsToDisplay.Where(l => l.IsSelected).ToList();
            if (!selectedDrafts.Any()) return;
            IsBusy = true;
            AddLog($"Sending {selectedDrafts.Count} emails...");
            foreach (var lead in selectedDrafts)
            {
                await _emailJsService.SendEmailAsync(lead.Email, lead.Name, CurrentUser.Name, lead.DraftSubject, lead.DraftBody);
                lead.IsContacted = true;
                lead.SentDate = DateTime.Now;
                lead.SentSubject = lead.DraftSubject;
                lead.SentBody = lead.DraftBody;
                lead.IsSelected = false;
                await _firestoreService.UpdateLeadAsync(lead, CurrentUser.UserId);
            }
            IsBusy = false;
            AddLog("All selected emails have been sent.");
        }

        private async Task SendIndividualEmailAsync(Lead lead)
        {
            if (lead == null || IsBusy) return;
            IsBusy = true;
            AddLog($"Sending email to {lead.Name}...");
            try
            {
                await _emailJsService.SendEmailAsync(lead.Email, lead.Name, CurrentUser.Name, lead.DraftSubject, lead.DraftBody);
                lead.IsContacted = true;
                lead.SentDate = DateTime.Now;
                lead.SentSubject = lead.DraftSubject;
                lead.SentBody = lead.DraftBody;
                lead.IsSelected = false;
                await _firestoreService.UpdateLeadAsync(lead, CurrentUser.UserId);
                AddLog($"Successfully sent email to {lead.Name}.");
            }
            catch (Exception ex)
            {
                AddLog($"Failed to send email to {lead.Name}: {ex.Message}");
            }
            finally { IsBusy = false; }
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected bool SetProperty<T>(ref T backingStore, T value, [CallerMemberName] string propertyName = "")
        {
            if (EqualityComparer<T>.Default.Equals(backingStore, value)) return false;
            backingStore = value;
            OnPropertyChanged(propertyName);
            return true;
        }
        protected void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}

