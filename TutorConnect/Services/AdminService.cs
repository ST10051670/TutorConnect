using Google.Cloud.Firestore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using TutorConnect.Models;
using TutorConnect.DTO;

namespace TutorConnect.Services
{
    public class AdminService
    {
        private readonly FirestoreDb _firestoreDb;
        public AdminService(FirebaseService firebaseService)
        {
            _firestoreDb = firebaseService.FirestoreDb;
        }

        #region Dashboard Methods

        public async Task<int> GetTotalStudentsAsync()
        {
            var snapshot = await _firestoreDb.Collection("Students").GetSnapshotAsync();
            return snapshot.Count;
        }

        public async Task<int> GetTotalTutorsAsync()
        {
            var snapshot = await _firestoreDb.Collection("Tutors").GetSnapshotAsync();
            return snapshot.Count;
        }

        // Fetch all bookings for dashboard display
        public async Task<List<Booking>> GetAllBookingsAsync()
        {
            var snapshot = await _firestoreDb.Collection("Bookings").GetSnapshotAsync();
            var bookings = snapshot.Documents.Select(d => d.ConvertTo<Booking>()).ToList();
            return bookings;
        }

        public async Task<int> GetSessionsCountForDateAsync(DateTime date)
        {
            var bookings = await GetAllBookingsAsync();
            return bookings.Count(b => b.BookingDate.Date == date.Date && !b.IsCancelled);
        }

        public async Task<decimal> GetRevenueForDateAsync(DateTime date)
        {
            var bookings = await GetAllBookingsAsync();
            return (decimal)bookings
                .Where(b => b.BookingDate.Date == date.Date && !b.IsCancelled)
                .Sum(b => b.PricePaid);
        }

        public async Task<List<TutorStatsModel>> GetTutorsOverviewAsync(int? year = null, int? month = null)
        {
            var tutorSnapshot = await _firestoreDb.Collection("Tutors").GetSnapshotAsync();
            var result = new List<TutorStatsModel>();

            int currentYear = year ?? DateTime.UtcNow.Year;
            int currentMonth = month ?? DateTime.UtcNow.Month;

            foreach (var doc in tutorSnapshot.Documents)
            {
                var tutorId = doc.Id;
                var name = doc.GetValue<string>("Name");
                var email = doc.GetValue<string>("Email");

                var bookingSnapshot = await _firestoreDb.Collection("Bookings")
                    .WhereEqualTo("TutorId", tutorId)
                    .GetSnapshotAsync();

                var bookings = bookingSnapshot.Documents
                    .Select(d => d.ConvertTo<Booking>())
                    .Where(b => b.Timestamp.Year == currentYear && b.Timestamp.Month == currentMonth)
                    .ToList();

                double loggedHours = bookings
                    .Where(b => b.HoursWorked.HasValue && !b.IsCancelled)
                    .Sum(b => b.HoursWorked.Value);

                double revenue = bookings
                    .Where(b => b.AmountEarned.HasValue && !b.IsCancelled)
                    .Sum(b => b.AmountEarned.Value);

                int sessionsBooked = bookings
                    .Count(b => b.HoursWorked.HasValue && !b.IsCancelled);

                result.Add(new TutorStatsModel
                {
                    UserId = tutorId,
                    Name = name,
                    Email = email,
                    LoggedHours = loggedHours,
                    Revenue = (decimal)revenue,
                    SessionsBooked = sessionsBooked
                });
            }

            return result;
        }

        // Return all bookings as SessionModel for dashboard bottom table
        public async Task<List<SessionModel>> GetSessionsForDateAsync(DateTime selectedDate)
        {
            var snapshot = await _firestoreDb.Collection("Bookings")
                .WhereEqualTo("BookingDate", selectedDate.Date) // only bookings for selected date
                .GetSnapshotAsync();

            var tutorsSnapshot = await _firestoreDb.Collection("Tutors").GetSnapshotAsync();
            var studentsSnapshot = await _firestoreDb.Collection("Students").GetSnapshotAsync();

            var tutorDict = tutorsSnapshot.Documents.ToDictionary(d => d.Id, d => d.GetValue<string>("Name"));
            var studentDict = studentsSnapshot.Documents.ToDictionary(d => d.Id, d => d.GetValue<string>("Name"));

            var sessions = new List<SessionModel>();

            foreach (var doc in snapshot.Documents)
            {
                var booking = doc.ConvertTo<Booking>();

                sessions.Add(new SessionModel
                {
                    Time = booking.BookingDate.Date,
                    TutorName = tutorDict.ContainsKey(booking.TutorId) ? tutorDict[booking.TutorId] : "Unknown Tutor",
                    StudentName = studentDict.ContainsKey(booking.StudentId) ? studentDict[booking.StudentId] : "Unknown Student",
                    Status = booking.IsCancelled ? "Cancelled" : (booking.LoggedAt.HasValue ? "Completed" : "Pending"),
                    Fee = (decimal)booking.PricePaid
                });
            }

            return sessions.OrderBy(s => s.Time).ToList();
        }


        #endregion

        #region All Tutors

        public async Task<List<TutorInfoModel>> GetAllTutorsAsync()
        {
            var snapshot = await _firestoreDb.Collection("Tutors").GetSnapshotAsync();
            var result = new List<TutorInfoModel>();

            foreach (var doc in snapshot.Documents)
            {
                result.Add(new TutorInfoModel
                {
                    Name = doc.GetValue<string>("Name"),
                    Email = doc.GetValue<string>("Email")
                });
            }

            return result;
        }

        #endregion

        //Google (2025)
        //Google Cloud Documentation.
        //Available at: https://docs.cloud.google.com/dotnet/docs/reference/Google.Cloud.Firestore/latest (Accessed: 30 September 2025).‌
    }
}
