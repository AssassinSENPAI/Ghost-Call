using GhostCall.Models;
using Java.Nio.FileNio;
using Plugin.Firebase.Firestore; // FIX: Added missing using statement
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;

namespace GhostCall.Services
{
    public class FirestoreService
    {
        private readonly IFirestore _firestore;

        public FirestoreService()
        {
            // FIX: Correctly access the current Firestore instance
            _firestore = CrossFirebaseFirestore.Current;
        }

        public async Task SaveUserProfileAsync(UserProfile profile)
        {
            await _firestore.Collection("users")
                .Document(profile.UserId)
                .SetAsync(profile);
        }

        public async Task<UserProfile> GetUserProfileAsync(string userId)
        {
            var document = await _firestore.Collection("users")
                .Document(userId)
                .GetAsync();
            return document.ToObject<UserProfile>();
        }

        public async Task AddLeadsAsync(IEnumerable<Lead> leads, string userId)
        {
            var collection = _firestore.Collection("users").Document(userId).Collection("leads");
            foreach (var lead in leads)
            {
                await collection.AddAsync(lead);
            }
        }

        public async Task UpdateLeadAsync(Lead lead, string userId)
        {
            // FIX: Use a dictionary to update specific fields instead of the whole object
            var updates = new Dictionary<string, object>
            {
                { nameof(Lead.Score), lead.Score },
                { nameof(Lead.AnalysisNotes), lead.AnalysisNotes },
                { nameof(Lead.Tags), lead.Tags.ToList() }, // Convert ObservableCollection to List for Firestore
                { nameof(Lead.IsDrafted), lead.IsDrafted },
                { nameof(Lead.DraftSubject), lead.DraftSubject },
                { nameof(Lead.DraftBody), lead.DraftBody },
                { nameof(Lead.IsContacted), lead.IsContacted },
                { nameof(Lead.SentSubject), lead.SentSubject },
                { nameof(Lead.SentBody), lead.SentBody },
                { nameof(Lead.SentDate), lead.SentDate }
            };

            await _firestore.Collection("users").Document(userId).Collection("leads")
                .Document(lead.Id)
                .UpdateAsync(updates);
        }

        public IListenerRegistration ListenForLeads(string userId, Action<List<Lead>> onUpdate)
        {
            return _firestore.Collection("users").Document(userId).Collection("leads")
                .OrderBy("CreatedAt", true)
                .AddSnapshotListener((snapshot, error) =>
                {
                    if (error != null)
                    {
                        Debug.WriteLine($"Firestore Listen Error: {error}");
                        return;
                    }
                    if (snapshot == null) return;

                    var leads = new List<Lead>();
                    foreach (var document in snapshot.Documents)
                    {
                        leads.Add(document.ToObject<Lead>());
                    }

                    MainThread.BeginInvokeOnMainThread(() => onUpdate(leads));
                });
        }
    }
}

