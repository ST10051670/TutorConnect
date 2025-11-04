using Google.Cloud.Firestore;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using TutorConnect.Models;
using TutorConnect.Services;

namespace TutorConnect.Controllers
{
    public class ChatController : Controller
    {
        private readonly ChatService _chatService;
        private readonly FirebaseService _firebaseService;
        private readonly TutorService _tutorService;

        public ChatController(ChatService chatService, FirebaseService firebaseService, TutorService tutorService)
        {
            _chatService = chatService;
            _firebaseService = firebaseService;
            _tutorService = tutorService;
        }

        //STUDENT ACTIONS 

        // Starts a chat between a student and a tutor
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> StartChat(string otherUserId)
        {
            string currentUserId = HttpContext.Session.GetString("UserId");
            if (string.IsNullOrEmpty(currentUserId) || string.IsNullOrEmpty(otherUserId))
                return BadRequest();

            string currentUserRole = HttpContext.Session.GetString("UserRole") ?? "Student";

            string studentId, tutorId;
            if (currentUserRole == "Tutor")
            {
                tutorId = currentUserId;
                studentId = otherUserId;
            }
            else
            {
                tutorId = otherUserId;
                studentId = currentUserId;
            }

            var chat = await _chatService.GetOrCreateChatAsync(studentId, tutorId);

            // Redirect to Chat page with correct chatId
            return RedirectToAction("Chat", new { chatId = chat.ChatId });
        }




        // Displays the chat conversation (for both student and tutor)
        public async Task<IActionResult> Chat(string chatId)
        {
            if (string.IsNullOrEmpty(chatId))
                return BadRequest();

            var chat = await _chatService.GetChatByIdAsync(chatId);
            if (chat == null) return NotFound();

            string currentUserId = HttpContext.Session.GetString("UserId");
            string currentUserRole = HttpContext.Session.GetString("UserRole") ?? "Student";

            Register otherUser = null;

            if (currentUserRole == "Student")
            {
                otherUser = await _firebaseService.GetUserByIdAsync(chat.TutorId);
                var tutorProfile = await _tutorService.GetTutorProfileAsync(chat.TutorId);

                if (tutorProfile != null && !string.IsNullOrEmpty(tutorProfile.ProfileImageBase64))
                {
                    if (otherUser == null) otherUser = new Register();
                    otherUser.ProfileImageBase64 = tutorProfile.ProfileImageBase64;
                }

                // Mark as read by student
                chat.LastReadByStudent = Timestamp.FromDateTime(DateTime.UtcNow);
                chat.UnreadBy.Remove(currentUserId);
                await _chatService.UpdateChatAsync(chat);
            }
            else
            {
                otherUser = await _firebaseService.GetUserByIdAsync(chat.StudentId);

                // Optional: mark tutor as read
                chat.UnreadBy.Remove(currentUserId);
                await _chatService.UpdateChatAsync(chat);
            }

            ViewBag.OtherUser = otherUser;
            return View(chat);
        }


        // Sends a message in a chat
        [HttpPost]
        public async Task<IActionResult> SendMessage(string threadId, string message)
        {
            string senderId = HttpContext.Session.GetString("UserId");
            if (string.IsNullOrEmpty(senderId) || string.IsNullOrWhiteSpace(message))
                return RedirectToAction("Chat", new { chatId = threadId });

            await _chatService.SendMessageAsync(threadId, new ChatMessage
            {
                SenderId = senderId,
                MessageText = message,
                SentAt = Timestamp.FromDateTime(DateTime.UtcNow)
            });

            return RedirectToAction("Chat", new { chatId = threadId });
        }

        // TUTOR ACTIONS 

        public async Task<IActionResult> TutorInbox()
        {
            string tutorId = HttpContext.Session.GetString("UserId");
            if (string.IsNullOrEmpty(tutorId))
                return RedirectToAction("Login", "Account");

            var chats = await _chatService.GetTutorChatsAsync(tutorId);

            var chatsWithNames = new List<(Chat chat, Register otherUser)>();
            foreach (var chat in chats)
            {
                var otherUser = await _firebaseService.GetUserByIdAsync(chat.StudentId);
                chatsWithNames.Add((chat, otherUser));
            }

            return View("TutorInbox", chatsWithNames);
        }

        // Opens a specific chat from tutor's inbox
        public async Task<IActionResult> TutorChat(string chatId)
        {
            if (string.IsNullOrEmpty(chatId))
                return BadRequest();

            var chat = await _chatService.GetChatByIdAsync(chatId);
            if (chat == null)
                return NotFound();

            // Get student info
            var student = await _firebaseService.GetUserByIdAsync(chat.StudentId);
            ViewBag.OtherUser = student;

            return View("Chat", chat);
        }

        //STUDENT INBOX 
        public async Task<IActionResult> StudentInbox()
        {
            string studentId = HttpContext.Session.GetString("UserId");
            if (string.IsNullOrEmpty(studentId))
                return RedirectToAction("Login", "Account");

            var chats = await _chatService.GetStudentChatsAsync(studentId);

            var chatsWithInfo = new List<(Chat, Register, TutorProfile)>();
            foreach (var chat in chats)
            {
                var tutor = await _firebaseService.GetUserByIdAsync(chat.TutorId);
                var tutorProfile = await _tutorService.GetTutorProfileAsync(chat.TutorId);

                // Pass the TutorProfile object
                chatsWithInfo.Add((chat, tutor, tutorProfile));
            }

            return View(chatsWithInfo);
        }



        public override async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            var userId = HttpContext.Session.GetString("UserId");
            var userRole = HttpContext.Session.GetString("UserRole");

            if (!string.IsNullOrEmpty(userId))
            {
                string profileImage = null;

                if (userRole == "Tutor")
                {
                    // 1️⃣ Check TutorProfile
                    var tutorProfile = await _tutorService.GetTutorProfileAsync(userId);
                    if (!string.IsNullOrEmpty(tutorProfile?.ProfileImageBase64))
                        profileImage = $"data:image/png;base64,{tutorProfile.ProfileImageBase64}";

                    // 2️⃣ Fallback: check Register object
                    if (profileImage == null)
                    {
                        var tutorRegister = await _firebaseService.GetUserByIdAsync(userId);
                        if (!string.IsNullOrEmpty(tutorRegister?.ProfileImageBase64))
                            profileImage = $"data:image/png;base64,{tutorRegister.ProfileImageBase64}";
                    }
                }
                else if (userRole == "Student")
                {
                    var studentRegister = await _firebaseService.GetUserByIdAsync(userId);
                    if (!string.IsNullOrEmpty(studentRegister?.ProfileImageBase64))
                        profileImage = $"data:image/png;base64,{studentRegister.ProfileImageBase64}";
                }

                ViewBag.ProfileImage = profileImage ?? Url.Content("~/images/Generic_PlaceHolder.jpg");
            }
            else
            {
                ViewBag.ProfileImage = Url.Content("~/images/Generic_PlaceHolder.jpg");
            }

            await next();
        }


    }
}

