using System.ComponentModel;
using System.Text.Json.Serialization;
using System.Runtime.CompilerServices;
using System.Collections.Generic;
using System;
using System.Linq;
using Microsoft.Maui.Graphics;
using System.Collections.ObjectModel;
using Plugin.Firebase.Firestore; // FIX: Added missing using statement
using Plugin.Firebase.Auth;

namespace GhostCall.Models
{
    public enum AnalysisState { NotStarted, Analyzing, Completed, Failed }

    public class Lead : INotifyPropertyChanged
    {
        // FIX: Added Id and CreatedAt properties for Firestore
        [FirestoreDocumentId]
        public string Id { get; set; }

        [FirestoreServerTimestamp("createdAt")]
        public Timestamp CreatedAt { get; set; }

        // --- All other properties remain the same ---
        private string _name;
        private bool _isSelected;
        private AnalysisState _analysisState;
        private bool _isExpanded;
        private int _score;
        private string _analysisNotes;
        private ObservableCollection<string> _tags = new ObservableCollection<string>();

        public string Name { get => _name; set => SetProperty(ref _name, value); }
        public string Justification { get; set; }
        public string Email { get; set; }
        public string WebsiteUrl { get; set; }
        public List<string> Socials { get; set; }

        [JsonIgnore]
        public bool IsSelected { get => _isSelected; set { SetProperty(ref _isSelected, value); OnPropertyChanged(); } }
        [JsonIgnore]
        public bool IsContacted { get; set; }
        [JsonIgnore]
        public AnalysisState AnalysisState { get => _analysisState; set { SetProperty(ref _analysisState, value); OnPropertyChanged(nameof(IsAnalyzing)); OnPropertyChanged(nameof(IsAnalyzed)); OnPropertyChanged(nameof(ScoreColor)); } }
        [JsonIgnore]
        public int Score { get => _score; set => SetProperty(ref _score, value); }
        [JsonIgnore]
        public string AnalysisNotes { get => _analysisNotes; set => SetProperty(ref _analysisNotes, value); }
        [JsonIgnore]
        public ObservableCollection<string> Tags { get => _tags; set => SetProperty(ref _tags, value); }

        [JsonIgnore]
        public bool IsDrafted { get; set; }
        [JsonIgnore]
        public string DraftSubject { get; set; }
        [JsonIgnore]
        public string DraftBody { get; set; }
        [JsonIgnore]
        public string SentSubject { get; set; }
        [JsonIgnore]
        public string SentBody { get; set; }
        [JsonIgnore]
        public DateTime? SentDate { get; set; }
        [JsonIgnore]
        public string SearchGoal { get; set; }

        [JsonIgnore]
        public bool IsExpanded { get => _isExpanded; set => SetProperty(ref _isExpanded, value); }
        [JsonIgnore]
        public bool IsAnalyzing => AnalysisState == AnalysisState.Analyzing;
        [JsonIgnore]
        public bool IsAnalyzed => AnalysisState == AnalysisState.Completed;
        [JsonIgnore]
        public string DisplayJustification => string.IsNullOrWhiteSpace(AnalysisNotes) ? Justification : AnalysisNotes;
        [JsonIgnore]
        public Color ScoreColor { get { if (Score > 75) return Color.FromArgb("#16a34a"); if (Score > 50) return Color.FromArgb("#f97316"); if (Score > 25) return Color.FromArgb("#facc15"); return Color.FromArgb("#6b7280"); } }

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

