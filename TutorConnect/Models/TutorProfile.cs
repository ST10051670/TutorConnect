using Google.Cloud.Firestore;
using System;
using System.Collections.Generic;

namespace TutorConnect.Models
{
    [FirestoreData]
    public class TutorProfile
    {
        [FirestoreProperty]
        public string UserId { get; set; }

        [FirestoreProperty]
        public bool IsAvailable { get; set; } = true;

        [FirestoreProperty]
        public string? Description { get; set; }

        [FirestoreProperty]
        public double AverageRating { get; set; } = 0;

        [FirestoreProperty]
        public List<int>? Ratings { get; set; }

        [FirestoreProperty]
        public string ProfileImageBase64 { get; set; } = "";

        [FirestoreProperty]
        public double OneOnOneHourlyRate { get; set; } 

        [FirestoreProperty]
        public double GroupHourlyRate { get; set; } 

        [FirestoreProperty]
        public Dictionary<string, List<TimeSlot>> WeeklyAvailability { get; set; } = new();

        [FirestoreProperty]
        public List<TutorReview> Reviews { get; set; } = new List<TutorReview>();

    }

    [FirestoreData]
    public class TimeSlot
    {
        [FirestoreProperty]
        public int Hour { get; set; } // starting hour

        [FirestoreProperty]
        public int StartHour { get; set; }

        [FirestoreProperty]
        public int EndHour { get; set; }

        [FirestoreProperty]
        public bool IsGroup { get; set; } = false;

        [FirestoreProperty]
        public bool IsAvailable { get; set; } = true;

        [FirestoreProperty]
        public int MaxStudents { get; set; } = 1;

        [FirestoreProperty]
        public double GroupPricePerHour { get; set; } = 0;

        [FirestoreProperty]
        public double OneOnOnePricePerHour { get; set; } = 0;

        [FirestoreProperty]
        public double GroupHourlyRate { get; set; } = 0;

    }
}

//wadepickett (2024).
//Part 4, add a model to an ASP.NET Core MVC app.
//Available at: https://learn.microsoft.com/en-us/aspnet/core/tutorials/first-mvc-app/adding-model?view=aspnetcore-9.0&tabs=visual-studio. (Accessed: 20 September 2025).‌