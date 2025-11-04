using Google.Cloud.Firestore;
using Microsoft.AspNetCore.Mvc;

namespace TutorConnect.Controllers
{
    public class NotificationController : Controller
    {
        private readonly FirestoreDb _firestoreDb;

        public NotificationController(FirestoreDb firestoreDb)
        {
            _firestoreDb = firestoreDb;
        }

        [HttpGet]
        public async Task<IActionResult> GetNotifications()
        {
            string userEmail = HttpContext.Session.GetString("UserEmail");
            if (string.IsNullOrEmpty(userEmail))
                return Json(new List<object>());

            var snapshot = await _firestoreDb.Collection("Notifications")
                .WhereEqualTo("UserEmail", userEmail)
                .OrderByDescending("CreatedAt")
                .Limit(10)
                .GetSnapshotAsync();

            var notifications = snapshot.Documents.Select(doc => new
            {
                id = doc.Id,
                userEmail = doc.ContainsField("UserEmail") ? doc.GetValue<string>("UserEmail") : "",
                message = doc.ContainsField("Message") ? doc.GetValue<string>("Message") : "No message",
                createdAt = doc.ContainsField("CreatedAt") ? doc.GetValue<Timestamp>("CreatedAt").ToDateTime().ToString("g") : ""
            }).ToList();

            return Json(notifications);
        }


        //Firebase. (n.d.).
        //Add data to Cloud Firestore | Firebase Documentation.
        //Available at: https://firebase.google.com/docs/firestore/manage-data/add-data. (Accessed: 25 September 2025).‌

        [HttpPost]
        public async Task<IActionResult> MarkAllAsRead()
        {
            string userEmail = HttpContext.Session.GetString("UserEmail");
            if (string.IsNullOrEmpty(userEmail))
                return BadRequest();

            var snapshot = await _firestoreDb.Collection("Notifications")
                .WhereEqualTo("UserEmail", userEmail)
                .WhereEqualTo("IsRead", false)
                .GetSnapshotAsync();

            foreach (var doc in snapshot.Documents)
            {
                await doc.Reference.UpdateAsync("IsRead", true);
            }

            return Ok();
        }

        //Delete Notification Method 
        public async Task<IActionResult> Delete(string id)
        {
            if (string.IsNullOrEmpty(id))
                return BadRequest("Notification ID is required");

            try
            {
                var docRef = _firestoreDb.Collection("Notifications").Document(id);
                await docRef.DeleteAsync();
                return Ok();
            }
            catch (Exception ex)
            {
                return BadRequest($"Error deleting notification: {ex.Message}");
            }
        }
    }
}
