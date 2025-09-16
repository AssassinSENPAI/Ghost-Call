using GhostCall.Models;
using Plugin.Firebase.Auth;
using System.Threading.Tasks;
using Plugin.Firebase.Firestore;

namespace GhostCall.Services
{
    public class AuthService
    {
        private readonly IFirebaseAuth _firebaseAuth;
        private readonly FirestoreService _firestoreService;

        public UserProfile CurrentUser { get; private set; }

        public AuthService(IFirebaseAuth firebaseAuth, FirestoreService firestoreService)
        {
            _firebaseAuth = firebaseAuth;
            _firestoreService = firestoreService;
        }

        public bool IsLoggedIn()
        {
            return _firebaseAuth.CurrentUser != null;
        }

        public async Task LoadUserProfileAsync()
        {
            if (IsLoggedIn())
            {
                CurrentUser = await _firestoreService.GetUserProfileAsync(_firebaseAuth.CurrentUser.Uid);
            }
        }

        // FIX: The method signature now correctly takes the UserProfile and password separately.
        public async Task SignUpAsync(UserProfile newUser, string password)
        {
            var result = await _firebaseAuth.CreateUserAsync(newUser.Email, password);
            newUser.UserId = result.User.Uid;
            await _firestoreService.SaveUserProfileAsync(newUser);
            CurrentUser = newUser;
        }

        public async Task LoginAsync(string email, string password)
        {
            await _firebaseAuth.SignInWithEmailAndPasswordAsync(email, password);
            await LoadUserProfileAsync();
        }

        public void Logout()
        {
            _firebaseAuth.SignOut();
            CurrentUser = null;
        }
    }
}

