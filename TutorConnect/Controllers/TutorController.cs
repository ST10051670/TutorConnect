using Google.Cloud.Firestore;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using TutorConnect.Models;
using TutorConnect.Services;

namespace TutorConnect.Controllers
{
    public class TutorController : Controller
    {
        private readonly FirebaseService _firebaseService;
        private readonly TutorService _tutorService;

        public TutorController(FirebaseService firebaseService, TutorService tutorService)
        {
            _firebaseService = firebaseService;
            _tutorService = tutorService;
        }

        #region Dashboard & Profile

        public async Task<IActionResult> Dashboard()
        {
            string userName = HttpContext.Session.GetString("UserName") ?? "Tutor";
            string userEmail = HttpContext.Session.GetString("UserEmail") ?? "";
            string userRole = HttpContext.Session.GetString("UserRole") ?? "Tutor";
            string userId = HttpContext.Session.GetString("UserId");

            ViewBag.UserName = userName;
            ViewBag.UserEmail = userEmail;
            ViewBag.UserRole = userRole;

            if (!string.IsNullOrEmpty(userId) && userRole == "Tutor")
            {
                // Get tutor profile
                var tutorProfile = await _tutorService.GetTutorProfileAsync(userId) ?? new TutorProfile { UserId = userId };
                ViewBag.TutorProfile = tutorProfile;

                // Fetch all bookings for this tutor to calculate rating
                var bookingsSnapshot = await _firebaseService.FirestoreDb
                    .Collection("Bookings")
                    .WhereEqualTo("TutorId", userId)
                    .GetSnapshotAsync();

                var reviews = new List<TutorReview>();

                foreach (var doc in bookingsSnapshot.Documents)
                {
                    var booking = doc.ConvertTo<Booking>();
                    if (!string.IsNullOrEmpty(booking.Review) && booking.Rating.HasValue)
                    {
                        reviews.Add(new TutorReview
                        {
                            BookingId = booking.BookingId,
                            StudentId = booking.StudentId,
                            StudentName = booking.StudentName,
                            ReviewText = booking.Review,
                            Rating = booking.Rating.Value,
                            Date = booking.BookingDate
                        });
                    }
                }

                double averageRating = reviews.Count > 0 ? reviews.Average(r => r.Rating) : 0;
                ViewBag.AverageRating = averageRating;
            }

            return View();
        }




        public async Task<IActionResult> MyProfile()
        {
            string userEmail = HttpContext.Session.GetString("UserEmail");
            string userRole = HttpContext.Session.GetString("UserRole");
            string userId = HttpContext.Session.GetString("UserId");

            if (string.IsNullOrEmpty(userEmail) || userRole != "Tutor" || string.IsNullOrEmpty(userId))
                return RedirectToAction("Login", "Account");

            var tutorRegister = await _firebaseService.GetUserByEmailAsync(userEmail);
            if (tutorRegister == null || tutorRegister.Role != "Tutor")
                return NotFound("Tutor not found.");

            var tutorProfile = await _tutorService.GetTutorProfileAsync(userId) ?? new TutorProfile { UserId = userId };
            ViewBag.TutorProfile = tutorProfile;

            // Fetch all bookings for this tutor
            var bookingsSnapshot = await _firebaseService.FirestoreDb
                .Collection("Bookings")
                .WhereEqualTo("TutorId", userId)
                .GetSnapshotAsync();

            var reviews = new List<TutorReview>();

            foreach (var doc in bookingsSnapshot.Documents)
            {
                var booking = doc.ConvertTo<Booking>();
                if (!string.IsNullOrEmpty(booking.Review) && booking.Rating.HasValue)
                {
                    reviews.Add(new TutorReview
                    {
                        BookingId = booking.BookingId,
                        StudentId = booking.StudentId,
                        StudentName = booking.StudentName,
                        ReviewText = booking.Review,
                        Rating = booking.Rating.Value,
                        Date = booking.BookingDate
                    });
                }
            }

            // Compute average rating
            double averageRating = reviews.Count > 0 ? reviews.Average(r => r.Rating) : 0;

            ViewBag.AverageRating = averageRating;
            ViewBag.BookingReviews = reviews;

            return View(tutorRegister);
        }



        #endregion

        #region Profile Updates

        public async Task<IActionResult> ToggleAvailability()
        {
            string userId = HttpContext.Session.GetString("UserId");
            string userRole = HttpContext.Session.GetString("UserRole");

            if (string.IsNullOrEmpty(userId) || userRole != "Tutor")
                return RedirectToAction("Login", "Account");

            await _tutorService.ToggleAvailabilityAsync(userId);
            return RedirectToAction("Dashboard");
        }

        [HttpPost]
        public async Task<IActionResult> UpdateDescription(string description)
        {
            string userId = HttpContext.Session.GetString("UserId");
            string userRole = HttpContext.Session.GetString("UserRole");

            if (string.IsNullOrEmpty(userId) || userRole != "Tutor")
                return RedirectToAction("Login", "Account");

            await _tutorService.UpdateDescriptionAsync(userId, description);
            return RedirectToAction("MyProfile");
        }

        [HttpPost]
        public async Task<IActionResult> UploadProfileImage(string CroppedImageBase64)
        {
            string userId = HttpContext.Session.GetString("UserId");
            string userRole = HttpContext.Session.GetString("UserRole");

            if (string.IsNullOrEmpty(userId) || userRole != "Tutor")
                return RedirectToAction("Login", "Account");

            if (!string.IsNullOrEmpty(CroppedImageBase64))
            {

                var base64 = CroppedImageBase64.Split(',').Last();
                await _tutorService.UpdateProfileImageAsync(userId, base64);
            }

            return Ok();
        }


        #endregion

        #region Availability Management

        public async Task<IActionResult> SetAvailability()
        {
            string userId = HttpContext.Session.GetString("UserId");
            string userRole = HttpContext.Session.GetString("UserRole");

            if (string.IsNullOrEmpty(userId) || userRole != "Tutor")
                return RedirectToAction("Login", "Account");

            var availability = await _tutorService.GetAvailableAsync(userId);
            var profile = await _tutorService.GetTutorProfileAsync(userId);

            ViewBag.OneOnOneHourlyRate = profile?.OneOnOneHourlyRate ?? 600;

            return View(availability);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetAvailability(Dictionary<string, List<TimeSlot>> model)
        {
            string userId = HttpContext.Session.GetString("UserId");
            string userRole = HttpContext.Session.GetString("UserRole");

            if (string.IsNullOrEmpty(userId) || userRole != "Tutor")
                return RedirectToAction("Login", "Account");

            // Get existing profile
            var profile = await _tutorService.GetTutorProfileAsync(userId) ?? new TutorProfile { UserId = userId };

            // Ensure WeeklyAvailability dictionary exists
            if (profile.WeeklyAvailability == null)
                profile.WeeklyAvailability = new Dictionary<string, List<TimeSlot>>();

            // Update availability
            foreach (var kvp in model)
            {
                var day = kvp.Key;
                var slots = kvp.Value;

                // Ensure the day exists in the dictionary
                if (!profile.WeeklyAvailability.ContainsKey(day))
                    profile.WeeklyAvailability[day] = new List<TimeSlot>();

                foreach (var slot in slots)
                {
                    var existingSlot = profile.WeeklyAvailability[day]
                        .FirstOrDefault(s => s.Hour == slot.Hour);

                    if (existingSlot != null)
                    {
                        existingSlot.IsAvailable = slot.IsAvailable;
                        existingSlot.IsGroup = slot.IsGroup;
                    }
                    else
                    {

                        profile.WeeklyAvailability[day].Add(slot);
                    }
                }
            }

            // Save profile with updated availability
            await _tutorService.AddOrUpdateTutorProfileAsync(profile);

            ViewBag.Message = "Availability saved successfully!";
            return View(await _tutorService.GetAvailableAsync(userId));
        }


        //Firebase. (n.d.).
        //Add data to Cloud Firestore | Firebase Documentation.
        //Available at: https://firebase.google.com/docs/firestore/manage-data/add-data. (Accessed: 25 September 2025).‌
        #endregion

        #region Bookings & Hours

        public async Task<IActionResult> MyBookings()
        {
            string tutorId = HttpContext.Session.GetString("UserId");
            if (string.IsNullOrEmpty(tutorId))
                return RedirectToAction("Login", "Account");

            // Fetch all bookings for this tutor
            var bookingsSnapshot = await _firebaseService.FirestoreDb
                .Collection("Bookings")
                .WhereEqualTo("TutorId", tutorId)
                .OrderBy("BookingDate")
                .OrderBy("Hour")
                .GetSnapshotAsync();

            var bookings = new List<(Booking booking, Register student)>();

            foreach (var doc in bookingsSnapshot.Documents)
            {
                var booking = doc.ConvertTo<Booking>();

                // Only include bookings that are not completed
                if (!booking.IsCompleted && !booking.IsCancelled)
                {
                    var student = await _firebaseService.GetUserByIdAsync(booking.StudentId);
                    if (student != null)
                    {
                        bookings.Add((booking, student));
                    }
                }
            }

            return View(bookings);
        }


        [HttpPost]
        public async Task<IActionResult> MarkSessionCompleted(string bookingId)
        {
            if (string.IsNullOrEmpty(bookingId))
                return BadRequest();

            // Get the booking
            var bookingSnapshot = await _firebaseService.FirestoreDb
                .Collection("Bookings")
                .WhereEqualTo("BookingId", bookingId)
                .GetSnapshotAsync();

            if (bookingSnapshot.Count == 0)
                return NotFound();

            var doc = bookingSnapshot.Documents[0];
            var booking = doc.ConvertTo<Booking>();

            // Mark session as completed
            booking.IsCompleted = true;                  // set completed
            booking.LoggedAt = DateTime.UtcNow;          //record timestamp
            booking.HoursWorked = booking.EndHour - booking.Hour;
            booking.AmountEarned = booking.PricePaid;
            booking.Status = "Completed";              

            // Save changes back to Firestore
            await doc.Reference.SetAsync(booking);

            return RedirectToAction("MyBookings");
        }



        public async Task<IActionResult> MonthlyHours()
        {
            string tutorId = HttpContext.Session.GetString("UserId");
            if (string.IsNullOrEmpty(tutorId))
                return RedirectToAction("Login", "Account");

            // Allowed statuses
            var allowedStatuses = new List<string> { "Upcoming", "Completed", "Cancelled" };

            // Fetch all bookings for this tutor with allowed statuses
            var snapshot = await _firebaseService.FirestoreDb
                .Collection("Bookings")
                .WhereEqualTo("TutorId", tutorId)
                .WhereIn("Status", allowedStatuses)
                .GetSnapshotAsync();

            var bookingsWithStudents = new List<MonthlyBookingViewModel>();

            foreach (var doc in snapshot.Documents)
            {
                var booking = doc.ConvertTo<Booking>();
                booking.BookingId = doc.Id; // ensure ID is set

                var student = await _firebaseService.GetUserByIdAsync(booking.StudentId);

                bookingsWithStudents.Add(new MonthlyBookingViewModel
                {
                    Booking = booking,
                    Student = student
                });
            }

      
            ViewBag.TotalHours = bookingsWithStudents
                .Where(b => b.Booking.IsCompleted && !b.Booking.IsCancelled && b.Booking.HoursWorked.HasValue)
                .Sum(b => b.Booking.HoursWorked.Value);

            ViewBag.TotalEarnings = bookingsWithStudents
                .Where(b => b.Booking.IsCompleted && !b.Booking.IsCancelled && b.Booking.AmountEarned.HasValue)
                .Sum(b => b.Booking.AmountEarned.Value);

            return View(bookingsWithStudents);
        }







        [HttpPost]
        public async Task<IActionResult> CancelSession(string bookingId)
        {
            if (string.IsNullOrEmpty(bookingId))
                return BadRequest();

            // Get the booking document
            var bookingSnapshot = await _firebaseService.FirestoreDb
                .Collection("Bookings")
                .WhereEqualTo("BookingId", bookingId)
                .GetSnapshotAsync();

            if (bookingSnapshot.Count == 0)
                return NotFound();

            var doc = bookingSnapshot.Documents[0];
            var booking = doc.ConvertTo<Booking>();

            // Mark session as cancelled
            booking.IsCancelled = true;

            booking.HoursWorked = 0;
            booking.AmountEarned = 0;
            booking.LoggedAt = null;
            booking.IsCompleted = false;

            await doc.Reference.SetAsync(booking);

            return RedirectToAction("MyBookings");
        }


        #endregion

        public override async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            // Set profile image for all actions if user is logged in
            var userId = HttpContext.Session.GetString("UserId");
            var userRole = HttpContext.Session.GetString("UserRole");

            if (!string.IsNullOrEmpty(userId) && userRole == "Tutor")
            {
                var tutorProfile = await _tutorService.GetTutorProfileAsync(userId);
                if (tutorProfile != null && !string.IsNullOrEmpty(tutorProfile.ProfileImageBase64))
                {
                    ViewBag.ProfileImage = $"data:image/png;base64,{tutorProfile.ProfileImageBase64}";
                }
                else
                {
                    ViewBag.ProfileImage = Url.Content("~/images/Generic_PlaceHolder.jpg");
                }
            }
            else
            {
                ViewBag.ProfileImage = Url.Content("~/images/Generic_PlaceHolder.jpg");
            }

            await next();
        }


    }
}
