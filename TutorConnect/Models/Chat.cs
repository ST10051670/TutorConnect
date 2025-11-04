using Google.Cloud.Firestore;
using System;
using System.Collections.Generic;

namespace TutorConnect.Models
{
    [FirestoreData]
    public class Chat
    {
        [FirestoreProperty]
        public string ChatId { get; set; } = Guid.NewGuid().ToString();

        [FirestoreProperty]
        public string StudentId { get; set; }

        [FirestoreProperty]
        public string TutorId { get; set; }

        [FirestoreProperty]
        public List<ChatMessage> Messages { get; set; } = new List<ChatMessage>();

        [FirestoreProperty]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Tracks which users have unread messages
        [FirestoreProperty]
        public List<string> UnreadBy { get; set; } = new List<string>();

        // Timestamp of last read by student
        [FirestoreProperty]
        public Timestamp? LastReadByStudent { get; set; }
    }

    [FirestoreData]
    public class ChatMessage
    {
        [FirestoreProperty]
        public string SenderId { get; set; }

        [FirestoreProperty]
        public string MessageText { get; set; }

        [FirestoreProperty]
        public Timestamp SentAt { get; set; }
    }
}

//wadepickett (2024).
//Part 4, add a model to an ASP.NET Core MVC app.
//Available at: https://learn.microsoft.com/en-us/aspnet/core/tutorials/first-mvc-app/adding-model?view=aspnetcore-9.0&tabs=visual-studio. (Accessed: 20 September 2025).‌