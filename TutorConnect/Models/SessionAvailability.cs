using Google.Cloud.Firestore;
using System;

namespace TutorConnect.Models
{
    public class SessionAvailability
    {
        [FirestoreProperty] public string TutorId { get; set; }
        [FirestoreProperty] public string Day { get; set; }
        [FirestoreProperty] public Timestamp Date { get; set; } 
        [FirestoreProperty] public int StartHour { get; set; }
        [FirestoreProperty] public int EndHour { get; set; }
        [FirestoreProperty] public bool IsGroup { get; set; }
        [FirestoreProperty] public int MaxStudents { get; set; } 
    }
}

//wadepickett (2024).
//Part 4, add a model to an ASP.NET Core MVC app.
//Available at: https://learn.microsoft.com/en-us/aspnet/core/tutorials/first-mvc-app/adding-model?view=aspnetcore-9.0&tabs=visual-studio. (Accessed: 20 September 2025).‌