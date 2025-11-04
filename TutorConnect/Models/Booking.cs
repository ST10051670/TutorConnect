using Google.Cloud.Firestore;
using System;

namespace TutorConnect.Models
{
    [FirestoreData]
    public class Booking
    {

        [FirestoreProperty]
        public string BookingId { get; set; } = Guid.NewGuid().ToString();
        [FirestoreProperty]
        public string TutorId { get; set; }

        [FirestoreProperty]
        public string StudentId { get; set; }

        [FirestoreProperty]
        public string Day { get; set; }

        [FirestoreProperty]
        public int Hour { get; set; }

        [FirestoreProperty]
        public int EndHour { get; set; }

        [FirestoreProperty]
        public bool IsGroup { get; set; }

        [FirestoreProperty]
        public double PricePaid { get; set; }

        [FirestoreProperty]
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;

        [FirestoreProperty]
        public double? HoursWorked { get; set; } 

        [FirestoreProperty]
        public DateTime? LoggedAt { get; set; }

        [FirestoreProperty]
        public bool IsCompleted { get; set; } = false;

        [FirestoreProperty]
        public double? AmountEarned { get; set; }

        [FirestoreProperty]
        public bool IsCancelled { get; set; } = false;

        [FirestoreProperty]
        public string Review { get; set; }

        [FirestoreProperty]
        public int? Rating { get; set; }

        [FirestoreProperty]
        public DateTime BookingDate { get; set; }

        [FirestoreProperty]
        public string StudentName { get; set; }

        [FirestoreProperty]
        public string Status { get; set; } = "Upcoming";


    }
}

//wadepickett (2024).
//Part 4, add a model to an ASP.NET Core MVC app.
//Available at: https://learn.microsoft.com/en-us/aspnet/core/tutorials/first-mvc-app/adding-model?view=aspnetcore-9.0&tabs=visual-studio. (Accessed: 20 September 2025).‌