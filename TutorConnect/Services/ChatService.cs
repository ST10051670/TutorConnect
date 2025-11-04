using Google.Cloud.Firestore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using TutorConnect.Models;

namespace TutorConnect.Services
{
    public class ChatService
    {
        private readonly FirestoreDb _firestoreDb;

        public ChatService(FirestoreDb firestoreDb)
        {
            _firestoreDb = firestoreDb;
        }

        public async Task<Chat> GetOrCreateChatAsync(string studentId, string tutorId)
        {
            var snapshot = await _firestoreDb.Collection("Chats")
                .WhereEqualTo("StudentId", studentId)
                .WhereEqualTo("TutorId", tutorId)
                .GetSnapshotAsync();

            if (snapshot.Count > 0)
                return snapshot.Documents[0].ConvertTo<Chat>();

            var newChat = new Chat
            {
                ChatId = Guid.NewGuid().ToString(),
                StudentId = studentId,
                TutorId = tutorId,
                Messages = new List<ChatMessage>(),
                UnreadBy = new List<string>()
            };

            await _firestoreDb.Collection("Chats").Document(newChat.ChatId).SetAsync(newChat);
            return newChat;
        }
        //Google (2025)
        //Google Cloud Documentation.
        //Available at: https://docs.cloud.google.com/dotnet/docs/reference/Google.Cloud.Firestore/latest (Accessed: 30 September 2025).‌

        public async Task SendMessageAsync(string chatId, ChatMessage message)
        {
            var docRef = _firestoreDb.Collection("Chats").Document(chatId);
            var chatSnapshot = await docRef.GetSnapshotAsync();
            if (!chatSnapshot.Exists) return;

            var chat = chatSnapshot.ConvertTo<Chat>();

            message.SentAt = Timestamp.FromDateTime(DateTime.UtcNow);
            chat.Messages.Add(message);

            // Add sender as read, other as unread
            chat.UnreadBy.Clear();
            chat.UnreadBy.Add(message.SenderId == chat.StudentId ? chat.TutorId : chat.StudentId);

            await docRef.SetAsync(chat);
        }

        public async Task UpdateChatAsync(Chat chat)
        {
            var docRef = _firestoreDb.Collection("Chats").Document(chat.ChatId);
            await docRef.SetAsync(chat);
        }

        public async Task<Chat?> GetChatByIdAsync(string chatId)
        {
            var docRef = _firestoreDb.Collection("Chats").Document(chatId);
            var snapshot = await docRef.GetSnapshotAsync();
            if (!snapshot.Exists) return null;

            return snapshot.ConvertTo<Chat>();
        }

        public async Task<List<Chat>> GetStudentChatsAsync(string studentId)
        {
            var snapshot = await _firestoreDb.Collection("Chats")
                .WhereEqualTo("StudentId", studentId)
                .GetSnapshotAsync();

            return snapshot.Documents
                .Select(d => d.ConvertTo<Chat>())
                .OrderByDescending(c => c.Messages?.LastOrDefault()?.SentAt.ToDateTime() ?? DateTime.MinValue)
                .ToList();
        }

        public async Task<List<Chat>> GetTutorChatsAsync(string tutorId)
        {
            var snapshot = await _firestoreDb.Collection("Chats")
                .WhereEqualTo("TutorId", tutorId)
                .GetSnapshotAsync();

            return snapshot.Documents
                .Select(d => d.ConvertTo<Chat>())
                .OrderByDescending(c => c.Messages?.LastOrDefault()?.SentAt.ToDateTime() ?? DateTime.MinValue)
                .ToList();
        }
    }
}
