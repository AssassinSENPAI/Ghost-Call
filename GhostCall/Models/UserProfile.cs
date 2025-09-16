using Plugin.Firebase.Firestore;
using Plugin.Firebase.Auth;

namespace GhostCall.Models
{
    public class UserProfile
    {
        [FirestoreDocumentId]
        public string UserId { get; set; } // The Firebase Auth UID

        [FirestoreProperty("name")]
        public string Name { get; set; }

        [FirestoreProperty("businessName")]
        public string BusinessName { get; set; }

        [FirestoreProperty("businessDescription")]
        public string BusinessDescription { get; set; }

        [FirestoreProperty("desiredCta")]
        public string DesiredCta { get; set; }

        [FirestoreProperty("email")]
        public string Email { get; set; }
    }
}

