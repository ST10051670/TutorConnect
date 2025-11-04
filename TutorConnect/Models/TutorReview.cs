using Google.Cloud.Firestore;
using System;

namespace TutorConnect.Models
{
    [FirestoreData]
    public class TutorReview
    {
        [FirestoreProperty]
        public string BookingId { get; set; }

        [FirestoreProperty]
        public string StudentId { get; set; }

        [FirestoreProperty]
        public string StudentName { get; set; }

        [FirestoreProperty]
        public string ReviewText { get; set; }

        [FirestoreProperty]
        public int Rating { get; set; } // ⭐ 1–5 stars

        [FirestoreProperty]
        public DateTime Date { get; set; } = DateTime.UtcNow;
    }
}

//wadepickett (2024).
//Part 4, add a model to an ASP.NET Core MVC app.
//Available at: https://learn.microsoft.com/en-us/aspnet/core/tutorials/first-mvc-app/adding-model?view=aspnetcore-9.0&tabs=visual-studio. (Accessed: 20 September 2025).‌
