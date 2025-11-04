using Google.Cloud.Firestore;
using System.Collections.Generic;
using System.Threading.Tasks;
using TutorConnect.Models;

namespace TutorConnect.Services
{
    public class StudentService
    {
        private readonly FirestoreDb _firestoreDb;

        public StudentService(FirestoreDb firestoreDb)
        {
            _firestoreDb = firestoreDb;
        }

        // Get all tutors who are currently available
        public async Task<List<Register>> GetAvailableTutorsAsync()
        {
            var availableTutors = new List<Register>();

            var tutorProfilesSnapshot = await _firestoreDb.Collection("TutorProfiles")
                .WhereEqualTo("IsAvailable", true)
                .GetSnapshotAsync();

            foreach (var doc in tutorProfilesSnapshot.Documents)
            {
                var profile = doc.ConvertTo<TutorProfile>();

                // Get the corresponding Register data for the tutor
                var tutorSnapshot = await _firestoreDb.Collection("Tutors")
                    .WhereEqualTo("UserId", profile.UserId)
                    .GetSnapshotAsync();

                if (tutorSnapshot.Count > 0)
                {
                    var tutorRegister = tutorSnapshot.Documents[0].ConvertTo<Register>();
                    availableTutors.Add(tutorRegister);
                }
            }

            return availableTutors;
        }

        public async Task<List<TutorProfile>> GetAvailableTutorProfilesAsync()
        {
            var snapshot = await _firestoreDb.Collection("TutorProfiles")
                                             .WhereEqualTo("IsAvailable", true)
                                             .GetSnapshotAsync();

            var tutors = snapshot.Documents.Select(doc => doc.ConvertTo<TutorProfile>()).ToList();
            return tutors;
        }

        public async Task CreateBookingAsync(string studentId, string tutorId, string day, int startHour, int endHour, bool isGroup, double hourlyRate, int maxStudents)
        {
            double totalPrice = isGroup ? hourlyRate * (endHour - startHour) : hourlyRate * (endHour - startHour);


            var booking = new Booking
            {
                StudentId = studentId,
                TutorId = tutorId,
                Day = day,
                Hour = startHour,
                EndHour = endHour,
                IsGroup = isGroup,
                PricePaid = totalPrice,
                Timestamp = DateTime.UtcNow
            };

            await _firestoreDb.Collection("Bookings").AddAsync(booking);
        }

        public async Task<List<BookingViewModel>> GetStudentBookingsAsync(string studentId)
        {
            var bookingsSnapshot = await _firestoreDb.Collection("Bookings")
                .WhereEqualTo("StudentId", studentId)
                .OrderByDescending("Timestamp")
                .GetSnapshotAsync();

            var bookings = new List<BookingViewModel>();

            foreach (var doc in bookingsSnapshot.Documents)
            {
                var booking = doc.ConvertTo<Booking>();

                // Get tutor info
                var tutorSnapshot = await _firestoreDb.Collection("Tutors")
                    .WhereEqualTo("UserId", booking.TutorId)
                    .GetSnapshotAsync();

                string tutorName = tutorSnapshot.Count > 0 ? tutorSnapshot.Documents[0].GetValue<string>("Name") : "Unknown Tutor";
                string tutorEmail = tutorSnapshot.Count > 0 ? tutorSnapshot.Documents[0].GetValue<string>("Email") : "";

                bookings.Add(new BookingViewModel
                {
                    Booking = booking,
                    StudentName = "",
                    StudentEmail = "",
                    TutorName = tutorName,
                    TutorEmail = tutorEmail
                });
            }

            return bookings;
        }

        public async Task<Register> GetTutorByIdAsync(string tutorId)
        {
            var snapshot = await _firestoreDb.Collection("Tutors")
                .WhereEqualTo("UserId", tutorId)
                .Limit(1)
                .GetSnapshotAsync();

            if (snapshot.Count == 0)
                return null;

            return snapshot.Documents[0].ConvertTo<Register>();
        }


    }
}

//Google (2025)
//Google Cloud Documentation.
//Available at: https://docs.cloud.google.com/dotnet/docs/reference/Google.Cloud.Firestore/latest (Accessed: 30 September 2025).‌