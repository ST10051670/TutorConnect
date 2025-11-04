using Google.Cloud.Firestore;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using TutorConnect.Helpers;
using TutorConnect.Models;
using TutorConnect.Services;
using System.Linq;


namespace TutorConnect.Controllers
{
    public class StudentController : Controller
    {
        private readonly StudentService _studentService;
        private readonly FirebaseService _firebaseService;
        private readonly TutorService _tutorService;

        public StudentController(StudentService studentService, FirebaseService firebaseService, TutorService tutorService)
        {
            _studentService = studentService;
            _firebaseService = firebaseService;
            _tutorService = tutorService;
        }

        // Dashboard view
        public IActionResult Dashboard()
        {
            ViewBag.UserName = HttpContext.Session.GetString("UserName") ?? "Student";
            ViewBag.UserEmail = HttpContext.Session.GetString("UserEmail") ?? "";
            ViewBag.UserRole = HttpContext.Session.GetString("UserRole") ?? "Student";

            return View();
        }

        // Book a tutor page
        public async Task<IActionResult> Book()
        {
            string userRole = HttpContext.Session.GetString("UserRole");
            if (userRole != "Student") return RedirectToAction("Login", "Account");

            List<TutorProfile> availableTutorProfiles = await _studentService.GetAvailableTutorProfilesAsync();

            var tutorsForView = new List<TutorDisplayView>();
            foreach (var profile in availableTutorProfiles.Where(p => p.IsAvailable))
            {
                var register = await _firebaseService.GetUserByIdAsync(profile.UserId);
                if (register != null && !string.IsNullOrEmpty(register.Name))
                {
                    tutorsForView.Add(new TutorDisplayView
                    {
                        Register = register,
                        Profile = profile
                    });
                }
            }

            return View(tutorsForView);
        }

        // View tutor details
        public async Task<IActionResult> Details(string userId)
        {
            if (string.IsNullOrEmpty(userId))
                return BadRequest("Invalid tutor.");

            var tutor = await _firebaseService.GetUserByIdAsync(userId);
            if (tutor == null || tutor.Role != "Tutor")
                return NotFound("Tutor not found.");

            var profile = await _tutorService.GetTutorProfileAsync(userId);
            ViewBag.TutorProfile = profile;

            // Fetch all bookings for this tutor
            var bookingSnapshot = await _firebaseService.FirestoreDb
                .Collection("Bookings")
                .WhereEqualTo("TutorId", userId)
                .GetSnapshotAsync();

            var reviews = new List<TutorReview>();
            var ratings = new List<int>();

            foreach (var doc in bookingSnapshot.Documents)
            {
                var booking = doc.ConvertTo<Booking>();
                if (!string.IsNullOrEmpty(booking.Review))
                {
                    // Fetch student info
                    var student = await _firebaseService.GetUserByIdAsync(booking.StudentId);

                    reviews.Add(new TutorReview
                    {
                        BookingId = booking.BookingId,
                        StudentId = booking.StudentId,
                        StudentName = student != null ? $"{student.Name} {student.Surname}" : "Unknown Student",
                        ReviewText = booking.Review,
                        Rating = booking.Rating ?? 0,
                        Date = booking.BookingDate
                    });

                    if (booking.Rating.HasValue)
                        ratings.Add(booking.Rating.Value);
                }
            }

            // Sort reviews by date descending
            reviews = reviews.OrderByDescending(r => r.Date).ToList();
            ViewBag.BookingReviews = reviews;

            // Calculate overall tutor rating (1–5 stars)
            ViewBag.OverallRating = ratings.Count > 0 ? ratings.Average() : 0;

            return View(tutor);
        }




        // Book now action
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BookNow(string TutorId, string Day, int Hour, bool IsGroup, DateTime BookingDate)
        {
            if (string.IsNullOrEmpty(TutorId))
                return BadRequest("Invalid tutor.");

            string studentId = HttpContext.Session.GetString("UserId");
            string studentName = HttpContext.Session.GetString("UserName");
            string studentEmail = HttpContext.Session.GetString("UserEmail");

            if (string.IsNullOrEmpty(studentId))
                return RedirectToAction("Login", "Account");

            var tutorProfile = await _tutorService.GetTutorProfileAsync(TutorId);
            if (tutorProfile == null || !tutorProfile.WeeklyAvailability.ContainsKey(Day))
                return NotFound("Tutor or day not found.");

            var bookingDateUtc = DateTime.SpecifyKind(BookingDate.Date, DateTimeKind.Utc);

            //  Use merged sessions 
            var mergedSessions = _tutorService.MergeAvailability(tutorProfile.WeeklyAvailability);
            if (!mergedSessions.ContainsKey(Day))
                return BadRequest("No sessions found for selected day.");

            var session = mergedSessions[Day].FirstOrDefault(ms => Hour >= ms.StartHour && Hour < ms.EndHour);
            if (session == null)
                return BadRequest("Selected time slot not found.");

            //  Handle group sessions 
            if (session.IsGroup)
            {
                var sessionCollection = _firebaseService.FirestoreDb.Collection("SessionAvailability");
                var sessionQuery = await sessionCollection
                    .WhereEqualTo("TutorId", TutorId)
                    .WhereEqualTo("Day", Day)
                    .WhereEqualTo("Date", bookingDateUtc)
                    .WhereEqualTo("StartHour", session.StartHour)
                    .GetSnapshotAsync();

                DocumentReference sessionDocRef;
                Dictionary<string, object> sessionData;

                if (sessionQuery.Count == 0)
                {
                    // Create new session availability record
                    sessionData = new Dictionary<string, object>
            {
                { "TutorId", TutorId },
                { "Day", Day },
                { "Date", bookingDateUtc },
                { "StartHour", session.StartHour },
                { "EndHour", session.EndHour },
                { "IsGroup", true },
                { "MaxStudents", session.MaxStudents - 1 } // immediately decrement
            };

                    sessionDocRef = await sessionCollection.AddAsync(sessionData);
                }
                else
                {
                    sessionDocRef = sessionQuery.Documents[0].Reference;
                    sessionData = sessionQuery.Documents[0].ToDictionary();

                    int currentSpots = Convert.ToInt32(sessionData["MaxStudents"]);
                    if (currentSpots <= 0)
                        return BadRequest("No spots left for this group session.");

                    sessionData["MaxStudents"] = currentSpots - 1;
                    await sessionDocRef.SetAsync(sessionData);
                }
            }
            else
            {
                // One-on-one: check if already booked
                var existingBookings = await _firebaseService.FirestoreDb.Collection("Bookings")
                    .WhereEqualTo("TutorId", TutorId)
                    .WhereEqualTo("BookingDate", bookingDateUtc)
                    .WhereEqualTo("Hour", session.StartHour)
                    .GetSnapshotAsync();

                if (existingBookings.Count > 0)
                    return BadRequest("This time slot is already booked for the selected date.");
            }

            //  Calculate total price using tutor profile rates 
            int duration = session.EndHour - session.StartHour;
            double totalPrice = session.IsGroup
                ? tutorProfile.GroupHourlyRate * duration
                : tutorProfile.OneOnOneHourlyRate * duration;

            //  Create booking record 
            var booking = new Booking
            {
                BookingId = Guid.NewGuid().ToString(), // unique BookingId
                StudentId = studentId,
                StudentName = studentName,
                TutorId = TutorId,
                Day = Day,
                Hour = session.StartHour,
                EndHour = session.EndHour,
                IsGroup = session.IsGroup,
                PricePaid = totalPrice,
                Timestamp = DateTime.UtcNow,
                BookingDate = bookingDateUtc,
                IsCompleted = false,
                IsCancelled = false
            };

            // --- Save booking to Firestore (once!) ---
            await _firebaseService.FirestoreDb.Collection("Bookings")
                .Document(booking.BookingId)
                .SetAsync(booking);

            // --- Notifications ---
            var tutorRegister = await _firebaseService.GetUserByIdAsync(TutorId);
            string tutorEmail = tutorRegister?.Email ?? "";
            string tutorName = $"{tutorRegister?.Name} {tutorRegister?.Surname}";

            if (!string.IsNullOrEmpty(tutorEmail))
            {
                await _firebaseService.FirestoreDb.Collection("Notifications").AddAsync(new Dictionary<string, object>
        {
            { "UserEmail", tutorEmail },
            { "Message", $"New booking from {studentName} on {Day}, {bookingDateUtc:dd MMM yyyy} at {session.StartHour}:00 - {session.EndHour}:00" },
            { "IsRead", false },
            { "CreatedAt", Timestamp.GetCurrentTimestamp() }
        });
            }

            if (!string.IsNullOrEmpty(studentEmail))
            {
                await _firebaseService.FirestoreDb.Collection("Notifications").AddAsync(new Dictionary<string, object>
        {
            { "UserEmail", studentEmail },
            { "Message", $"Your booking with {tutorName} on {Day}, {bookingDateUtc:dd MMM yyyy} at {session.StartHour}:00 - {session.EndHour}:00 is confirmed" },
            { "IsRead", false },
            { "CreatedAt", Timestamp.GetCurrentTimestamp() }
        });
            }

            TempData["Message"] = $"Booking confirmed for {Day}, {bookingDateUtc:dd MMM yyyy} at {session.StartHour}:00 - {session.EndHour}:00 ({(session.IsGroup ? "Group" : "One-on-One")}) for R{totalPrice}.";

            return RedirectToAction("CreateBooking", new { tutorId = TutorId });
        }








        // Create booking page
        public async Task<IActionResult> CreateBooking(string tutorId)
        {
            if (string.IsNullOrEmpty(tutorId))
                return BadRequest("Invalid tutor.");

            var tutorRegister = await _firebaseService.GetUserByIdAsync(tutorId);
            if (tutorRegister == null || tutorRegister.Role != "Tutor")
                return NotFound("Tutor not found.");

            var tutorProfile = await _tutorService.GetTutorProfileAsync(tutorId);

            // Fetch tutor-selected availability only
            var weeklyAvailability = tutorProfile?.WeeklyAvailability ?? new Dictionary<string, List<TimeSlot>>();

            var weeklyAvailabilityMerged = new Dictionary<string, List<MergedSession>>();

            foreach (var day in weeklyAvailability.Keys)
            {
                // Include both available one-on-one and group slots
                var slots = weeklyAvailability[day]
                    .Where(s => s.IsAvailable || s.IsGroup)
                    .OrderBy(s => s.Hour)
                    .ToList();

                if (slots.Count == 0) continue;

                var mergedSlots = new List<MergedSession>();
                int i = 0;

                while (i < slots.Count)
                {
                    var current = slots[i];
                    int startHour = current.Hour;
                    int endHour = startHour + 1;

                    if (current.IsGroup)
                    {
                        // Merge consecutive group slots
                        int j = i + 1;
                        while (j < slots.Count && slots[j].IsGroup && slots[j].Hour == endHour)
                        {
                            endHour++;
                            j++;
                        }

                        mergedSlots.Add(new MergedSession
                        {
                            TutorId = tutorId,
                            Day = day,
                            StartHour = startHour,
                            EndHour = endHour,
                            IsGroup = true,
                            GroupPricePerHour = tutorProfile.GroupHourlyRate,
                            HourlyRate = tutorProfile.GroupHourlyRate,
                            MaxStudents = current.MaxStudents,
                            RegisteredStudents = 0
                        });

                        i = j;
                    }
                    else
                    {
                        // One-on-one session
                        mergedSlots.Add(new MergedSession
                        {
                            TutorId = tutorId,
                            Day = day,
                            StartHour = startHour,
                            EndHour = endHour,
                            IsGroup = false,
                            HourlyRate = tutorProfile.OneOnOneHourlyRate,
                            MaxStudents = 1,
                            RegisteredStudents = 0
                        });

                        i++;
                    }
                }

                if (mergedSlots.Count > 0)
                    weeklyAvailabilityMerged[day] = mergedSlots;
            }


            var model = new TutorBookingView
            {
                TutorRegister = tutorRegister,
                TutorProfile = tutorProfile,
                WeeklyAvailabilityMerged = weeklyAvailabilityMerged
            };

            return View(model);
        }


        //Firebase. (n.d.).
        //Add data to Cloud Firestore | Firebase Documentation.
        //Available at: https://firebase.google.com/docs/firestore/manage-data/add-data. (Accessed: 25 September 2025).‌


        // My bookings page
        public async Task<IActionResult> MyBookings()
        {
            string studentId = HttpContext.Session.GetString("UserId");
            if (string.IsNullOrEmpty(studentId))
                return RedirectToAction("Login", "Account");

            // Fetch all bookings for the student
            var bookingsSnapshot = await _firebaseService.FirestoreDb
                .Collection("Bookings")
                .WhereEqualTo("StudentId", studentId)
                .GetSnapshotAsync();

            var bookings = new List<Booking>();

            foreach (var doc in bookingsSnapshot.Documents)
            {
                var booking = doc.ConvertTo<Booking>();
                booking.BookingId = doc.Id; // ensure BookingId is set
                bookings.Add(booking);
            }

            // Separate bookings into pending (upcoming) and completed (past)
            var pendingBookings = bookings
                .Where(b => !b.IsCompleted && !b.IsCancelled)
                .OrderBy(b => b.BookingDate)
                .ThenBy(b => b.Hour)
                .ToList();

            var completedBookings = bookings
                .Where(b => b.IsCompleted || b.IsCancelled)
                .OrderByDescending(b => b.BookingDate)
                .ThenByDescending(b => b.Hour)
                .ToList();

            var pendingViewModels = pendingBookings.Select(b => new BookingViewModel
            {
                Booking = b,
                TutorName = "",  
                TutorEmail = ""
            }).ToList();

            var completedViewModels = completedBookings.Select(b => new BookingViewModel
            {
                Booking = b,
                TutorName = "", 
                TutorEmail = ""
            }).ToList();

            // Pass both lists to the view using a ViewModel
            var model = new MyBookingsViewModel
            {
                UpcomingBookings = pendingViewModels,
                PastBookings = completedViewModels
            };

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> WriteReview(string bookingId)
        {
            if (string.IsNullOrEmpty(bookingId))
                return BadRequest("Invalid booking ID.");

            var bookingDoc = await _firebaseService.FirestoreDb
                .Collection("Bookings")
                .Document(bookingId)  // fetch by document ID
                .GetSnapshotAsync();

            if (!bookingDoc.Exists)
                return NotFound("Booking not found.");

            var booking = bookingDoc.ConvertTo<Booking>();

            // Fetch tutor info
            var tutor = await _firebaseService.GetUserByIdAsync(booking.TutorId);
            if (tutor == null)
                return NotFound("Tutor not found.");

            var model = new ReviewViewModel
            {
                BookingId = booking.BookingId,
                TutorId = booking.TutorId,
                TutorName = $"{tutor.Name} {tutor.Surname}"
            };

            return View(model);
        }



        // POST: SubmitReview
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubmitReview(ReviewViewModel model)
        {
            if (string.IsNullOrWhiteSpace(model.ReviewText) && model.StarRating == 0)
            {
                ViewData["ReviewError"] = "Please provide a review or a star rating.";
                return View("WriteReview", model);
            }

            var bookingDoc = await _firebaseService.FirestoreDb
                .Collection("Bookings")
                .Document(model.BookingId)  // fetch directly by doc ID
                .GetSnapshotAsync();

            if (!bookingDoc.Exists)
            {
                ViewData["ReviewError"] = "Booking not found.";
                return View("WriteReview", model);
            }

            var booking = bookingDoc.ConvertTo<Booking>();

            // Update tutor profile
            var tutorRef = _firebaseService.FirestoreDb.Collection("TutorProfiles").Document(model.TutorId);
            var tutorSnap = await tutorRef.GetSnapshotAsync();

            if (tutorSnap.Exists)
            {
                var tutorProfile = tutorSnap.ConvertTo<TutorProfile>();

                tutorProfile.Reviews ??= new List<TutorReview>();
                tutorProfile.Ratings ??= new List<int>();

                var newReview = new TutorReview
                {
                    BookingId = model.BookingId,
                    StudentId = booking.StudentId,
                    StudentName = booking.StudentName,
                    ReviewText = model.ReviewText,
                    Rating = model.StarRating,
                    Date = DateTime.UtcNow
                };

                tutorProfile.Reviews.Add(newReview);

                if (model.StarRating > 0)
                {
                    tutorProfile.Ratings.Add(model.StarRating);
                    tutorProfile.AverageRating = tutorProfile.Ratings.Average();
                }

                await tutorRef.SetAsync(tutorProfile, SetOptions.MergeAll);
            }

            // Update booking document
            var updates = new Dictionary<string, object>();
            if (!string.IsNullOrWhiteSpace(model.ReviewText))
                updates["Review"] = model.ReviewText;
            if (model.StarRating > 0)
                updates["Rating"] = model.StarRating;

            if (updates.Count > 0)
                await bookingDoc.Reference.UpdateAsync(updates);

            TempData["Message"] = "Your review has been submitted successfully!";
            return RedirectToAction("MyBookings");
        }

        //Firebase. (n.d.).
        //Add data to Cloud Firestore | Firebase Documentation.
        //Available at: https://firebase.google.com/docs/firestore/manage-data/add-data. (Accessed: 25 September 2025).‌


        #region Profile Updates

        // GET: Student profile page
        public async Task<IActionResult> MyProfile()
        {
            string userEmail = HttpContext.Session.GetString("UserEmail");
            string userRole = HttpContext.Session.GetString("UserRole");
            string userId = HttpContext.Session.GetString("UserId");

            if (string.IsNullOrEmpty(userEmail) || userRole != "Student" || string.IsNullOrEmpty(userId))
                return RedirectToAction("Login", "Account");

            var studentRegister = await _firebaseService.GetUserByEmailAsync(userEmail);
            if (studentRegister == null || studentRegister.Role != "Student")
                return NotFound("Student not found.");

            ViewBag.StudentProfile = studentRegister;

            // Show profile image or default placeholder
            string profileImageBase64 = !string.IsNullOrEmpty(studentRegister.ProfileImageBase64)
                ? $"data:image/png;base64,{studentRegister.ProfileImageBase64}"
                : "/images/Generic_PlaceHolder.jpg";

            ViewBag.ProfileImage = profileImageBase64;

            return View(studentRegister);
        }

        // POST: Upload student profile image
        [HttpPost]
        public async Task<IActionResult> UploadProfileImage(string CroppedImageBase64)
        {
            string userId = HttpContext.Session.GetString("UserId");
            string userRole = HttpContext.Session.GetString("UserRole");

            if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(userRole))
                return RedirectToAction("Login", "Account");

            if (!string.IsNullOrEmpty(CroppedImageBase64))
            {
                // Remove data URI prefix if present
                var base64Data = CroppedImageBase64.Split(',').Last();

                string collectionName = userRole == "Tutor" ? "Tutors" : "Students";
                var userRef = _firebaseService.FirestoreDb.Collection(collectionName).Document(userId);

                await userRef.UpdateAsync(new Dictionary<string, object>
        {
            { "ProfileImageBase64", base64Data }
        });

                // Update session ViewBag for immediate navbar update on the same page
                ViewBag.ProfileImage = $"data:image/png;base64,{base64Data}";
            }

            return RedirectToAction("MyProfile");
        }



        public override async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            string userId = HttpContext.Session.GetString("UserId");
            string userRole = HttpContext.Session.GetString("UserRole");

            if (!string.IsNullOrEmpty(userId))
            {
                string collectionName = userRole == "Tutor" ? "Tutors" : "Students";
                var userDoc = await _firebaseService.FirestoreDb.Collection(collectionName).Document(userId).GetSnapshotAsync();

                if (userDoc.Exists && userDoc.TryGetValue("ProfileImageBase64", out string profileBase64) && !string.IsNullOrEmpty(profileBase64))
                {
                    ViewBag.ProfileImage = $"data:image/png;base64,{profileBase64}";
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

        public async Task<IActionResult> Chat(string chatId)
        {
            string currentUserId = HttpContext.Session.GetString("UserId");
            string userRole = HttpContext.Session.GetString("UserRole");

            if (userRole != "Student" || string.IsNullOrEmpty(currentUserId))
                return RedirectToAction("Login", "Account");

            // Fetch chat
            var chatSnapshot = await _firebaseService.FirestoreDb
                .Collection("Chats")
                .WhereEqualTo("ChatId", chatId)
                .Limit(1)
                .GetSnapshotAsync();

            if (chatSnapshot.Count == 0) return NotFound();

            var chat = chatSnapshot.Documents[0].ConvertTo<Chat>();

            // Fetch tutor Register info
            var tutorRegisterSnapshot = await _firebaseService.FirestoreDb
                .Collection("Tutors")
                .WhereEqualTo("UserId", chat.TutorId)
                .Limit(1)
                .GetSnapshotAsync();

            Register tutorRegister = tutorRegisterSnapshot.Count > 0
                ? tutorRegisterSnapshot.Documents[0].ConvertTo<Register>()
                : null;

            // Fetch TutorProfile image from Firestore
            var tutorProfile = await _tutorService.GetTutorProfileAsync(chat.TutorId);

            if (tutorProfile != null && !string.IsNullOrEmpty(tutorProfile.ProfileImageBase64))
            {
                if (tutorRegister == null)
                    tutorRegister = new Register(); // fallback object

                // Assign profile image from TutorProfile
                tutorRegister.ProfileImageBase64 = tutorProfile.ProfileImageBase64;
            }

            ViewBag.OtherUser = tutorRegister;

            return View(chat);
        }




        #endregion

    }
}
