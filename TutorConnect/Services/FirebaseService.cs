using FirebaseAdmin;
using FirebaseAdmin.Auth;
using Google.Apis.Auth.OAuth2;
using Google.Cloud.Firestore;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using TutorConnect.Models;

namespace TutorConnect.Services
{
    public class FirebaseService
    {
        private readonly FirestoreDb _firestoreDb;

        // Expose FirestoreDb as a property
        public FirestoreDb FirestoreDb => _firestoreDb;

        public FirebaseService(IConfiguration config)
        {
            string projectId = config["Firebase:ProjectId"];

            string credentialsPath = Path.Combine(Directory.GetCurrentDirectory(), config["Firebase:CredentialsPath"]);

            if (!File.Exists(credentialsPath))
                throw new FileNotFoundException("Firebase credentials file not found", credentialsPath);

            // Initialize Firebase Admin SDK once
            if (FirebaseApp.DefaultInstance == null)
            {
                FirebaseApp.Create(new AppOptions()
                {
                    Credential = GoogleCredential.FromFile(credentialsPath)
                });
            }

            // Initialize Firestore
            _firestoreDb = new FirestoreDbBuilder
            {
                ProjectId = projectId,
                Credential = GoogleCredential.FromFile(credentialsPath)
            }.Build();
        }

        #region User Methods

        public async Task<UserRecord> CreateUserAsync(Register user)
        {
            // Create in Firebase Authentication
            var args = new UserRecordArgs
            {
                Email = user.Email,
                Password = user.Password,
                DisplayName = $"{user.Name} {user.Surname}"
            };

            UserRecord userRecord = await FirebaseAuth.DefaultInstance.CreateUserAsync(args);
            user.UserId = userRecord.Uid;

            // Save to Firestore (existing collection names with capital letters)
            string collectionName = user.Role == "Tutor" ? "Tutors" : "Students";
            DocumentReference docRef = _firestoreDb.Collection(collectionName).Document(user.UserId);

            var userData = new Dictionary<string, object>
            {
                { "UserId", user.UserId },
                { "Name", user.Name },
                { "Surname", user.Surname },
                { "Email", user.Email },
                { "PhoneNumber", user.PhoneNumber },
                { "Role", user.Role },
                { "Qualifications", user.Qualifications },
                { "Expertise", user.Expertise },
                { "ProfileImageBase64", user.ProfileImageBase64 }
            };

            await docRef.SetAsync(userData);

            return userRecord;
        }

        public async Task<Register?> GetUserByEmailAsync(string email)
        {
            var tutorSnapshot = await _firestoreDb.Collection("Tutors")
                .WhereEqualTo("Email", email)
                .Limit(1)
                .GetSnapshotAsync();

            if (tutorSnapshot.Count > 0)
                return tutorSnapshot.Documents[0].ConvertTo<Register>();

            var studentSnapshot = await _firestoreDb.Collection("Students")
                .WhereEqualTo("Email", email)
                .Limit(1)
                .GetSnapshotAsync();

            if (studentSnapshot.Count > 0)
                return studentSnapshot.Documents[0].ConvertTo<Register>();

            return null;
        }

        public async Task<Register?> GetUserByIdAsync(string userId)
        {
            var tutorSnapshot = await _firestoreDb.Collection("Tutors")
                .WhereEqualTo("UserId", userId)
                .Limit(1)
                .GetSnapshotAsync();

            if (tutorSnapshot.Count > 0)
                return tutorSnapshot.Documents[0].ConvertTo<Register>();

            var studentSnapshot = await _firestoreDb.Collection("Students")
                .WhereEqualTo("UserId", userId)
                .Limit(1)
                .GetSnapshotAsync();

            if (studentSnapshot.Count > 0)
                return studentSnapshot.Documents[0].ConvertTo<Register>();

            return null;
        }

        #endregion

        #region Admin Methods

        public async Task CreateAdminAsync(Admin admin)
        {
            if (admin == null) throw new ArgumentNullException(nameof(admin));

            // Save full Admin object in Firestore
            DocumentReference docRef = _firestoreDb.Collection("Admins").Document(admin.AdminId);
            await docRef.SetAsync(admin);
        }



        public async Task<Admin?> GetAdminByEmailAsync(string email)
        {
            var snapshot = await _firestoreDb.Collection("Admins")
                .WhereEqualTo("Email", email)
                .Limit(1)
                .GetSnapshotAsync();

            if (snapshot.Count > 0)
                return snapshot.Documents.First().ConvertTo<Admin>();

            return null;
        }

        #endregion

        public async Task<List<Register>> GetAllTutorsAsync()
        {
            var snapshot = await FirestoreDb.Collection("Tutors").GetSnapshotAsync();
            return snapshot.Documents.Select(d => d.ConvertTo<Register>()).ToList();
        }

        public async Task<List<Register>> GetAllStudentsAsync()
        {
            var snapshot = await FirestoreDb.Collection("Students").GetSnapshotAsync();
            return snapshot.Documents.Select(d => d.ConvertTo<Register>()).ToList();
        }

        public async Task<List<Register>> GetAllAdminsAsync()
        {
            var snapshot = await FirestoreDb.Collection("Admins").GetSnapshotAsync();
            return snapshot.Documents.Select(d => d.ConvertTo<Register>()).ToList();
        }

    }
}

//Google (2025)
//Google Cloud Documentation.
//Available at: https://docs.cloud.google.com/dotnet/docs/reference/Google.Cloud.Firestore/latest (Accessed: 30 September 2025).‌