using FirebaseAdmin.Auth;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using TutorConnect.Models;
using TutorConnect.Services;

namespace TutorConnect.Controllers
{
    public class AdminController : Controller
    {
        private readonly FirebaseService _firebaseService;
        private readonly AdminService _adminService;
        private readonly TutorService _tutorService;

        public AdminController(FirebaseService firebaseService, AdminService adminService, TutorService tutorService)
        {
            _firebaseService = firebaseService;
            _adminService = adminService;
            _tutorService = tutorService; // assign the injected service
        }

        #region Register Admin

        [HttpGet]
        public IActionResult RegisterAdmin()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> RegisterAdmin(Register model)
        {
            if (string.IsNullOrEmpty(model.Role))
            {
                ModelState.AddModelError("Role", "Role is required.");
                return View(model);
            }

            // Validate tutor-specific fields if role is Tutor
            if (model.Role == "Tutor")
            {
                if (string.IsNullOrEmpty(model.Qualifications))
                    ModelState.AddModelError("Qualifications", "Qualifications are required.");

                if (string.IsNullOrEmpty(model.Expertise))
                    ModelState.AddModelError("Expertise", "Expertise is required.");
            }

            if (!ModelState.IsValid)
                return View(model);

            try
            {
                // Create Firebase Auth user
                var userRecordArgs = new FirebaseAdmin.Auth.UserRecordArgs
                {
                    Email = model.Email,
                    Password = model.Password,
                    DisplayName = $"{model.Name} {model.Surname}"
                };

                var userRecord = await FirebaseAdmin.Auth.FirebaseAuth.DefaultInstance.CreateUserAsync(userRecordArgs);
                model.UserId = userRecord.Uid;

                // Assign default profile image
                string defaultImagePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/images/Generic_PlaceHolder.jpg");
                byte[] imageBytes = await System.IO.File.ReadAllBytesAsync(defaultImagePath);
                model.ProfileImageBase64 = Convert.ToBase64String(imageBytes);

                model.Password = null; // Clear password

                // Save to Firestore
                string collection = model.Role == "Admin" ? "Admins" : "Tutors";
                await _firebaseService.FirestoreDb.Collection(collection).Document(model.UserId).SetAsync(model);

                TempData["SuccessMessage"] = $"{model.Role} registered successfully!";
                return RedirectToAction("RegisterAdmin");
            }
            catch (FirebaseAdmin.Auth.FirebaseAuthException fae) when (fae.AuthErrorCode == FirebaseAdmin.Auth.AuthErrorCode.EmailAlreadyExists)
            {
                ModelState.AddModelError("", "This email is already registered.");
                return View(model);
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", "Registration failed: " + ex.Message);
                return View(model);
            }
        }

        //Firebase. (n.d.).
        //Add data to Cloud Firestore | Firebase Documentation.
        //Available at: https://firebase.google.com/docs/firestore/manage-data/add-data. (Accessed: 20 September 2025).‌

        #endregion

        #region Admin Dashboard

        [HttpGet]
        public async Task<IActionResult> Dashboard(DateTime? date)
        {
            await SetProfileImageAsync();
            var selectedDate = date ?? DateTime.Today;

            var model = new AdminDashboardViewModel
            {
                SelectedDate = selectedDate
            };

            // Fetch counts
            model.TotalStudents = await _adminService.GetTotalStudentsAsync();
            model.TotalTutors = await _adminService.GetTotalTutorsAsync();

            // Fetch all bookings
            var allBookings = await _adminService.GetAllBookingsAsync();

            // Filter bookings for the selected date
            var filteredBookings = allBookings
                .Where(b => b.BookingDate.Date == selectedDate.Date)
                .ToList();

            // Compute sessions today and revenue today, considering Status and IsCompleted
            var activeBookings = filteredBookings
                .Where(b => !b.IsCancelled && (b.IsCompleted || b.Status == "Upcoming"))
                .ToList();

            model.SessionsToday = activeBookings.Count;
            model.RevenueToday = (decimal)activeBookings.Sum(b => b.PricePaid);

            // Build TutorStats
            var tutors = await _firebaseService.GetAllTutorsAsync();
            var tutorStats = new List<TutorStatsModel>();

            foreach (var tutor in tutors)
            {
                var tutorBookings = allBookings
                    .Where(b => b.TutorId == tutor.UserId && !b.IsCancelled)
                    .ToList();

                tutorStats.Add(new TutorStatsModel
                {
                    UserId = tutor.UserId,
                    Name = tutor.Name,
                    Email = tutor.Email,
                    LoggedHours = tutorBookings.Sum(b => b.HoursWorked ?? 0),
                    Revenue = (decimal)tutorBookings.Sum(b => b.AmountEarned ?? 0),
                    SessionsBooked = tutorBookings.Count
                });
            }

            model.TutorStats = tutorStats;

            // Build SessionsForDate with all bookings (including cancelled)
            var students = await _firebaseService.GetAllStudentsAsync();
            var studentDict = students.ToDictionary(s => s.UserId, s => s.Name);

            model.SessionsForDate = filteredBookings
      .Select(b => new SessionModel
      {
          Time = b.BookingDate,
          StudentName = studentDict.ContainsKey(b.StudentId) ? studentDict[b.StudentId] : "Unknown Student",
          TutorName = tutors.FirstOrDefault(t => t.UserId == b.TutorId)?.Name ?? "Unknown Tutor",
          Status = b.IsCancelled ? "Cancelled"
                 : b.IsCompleted ? "Completed"
                 : "Upcoming",
          Fee = (decimal)b.PricePaid
      })
      .OrderBy(b => b.Time)
      .ToList();



            return View(model);
        }



        #endregion

        public async Task<IActionResult> Users()
        {
            var model = new UsersViewModel
            {
                Tutors = await _firebaseService.GetAllTutorsAsync(),
                Students = await _firebaseService.GetAllStudentsAsync(),
                Admins = await _firebaseService.GetAllAdminsAsync()
            };

            return View(model);
        }

        private async Task SetProfileImageAsync()
        {
            string? userRole = HttpContext.Session.GetString("UserRole");
            string? userId = HttpContext.Session.GetString("UserId");

            string imageBase64 = null;

            if (!string.IsNullOrEmpty(userRole) && !string.IsNullOrEmpty(userId))
            {
                if (userRole == "Admin")
                {
                    var admin = await _firebaseService.GetAdminByEmailAsync(HttpContext.Session.GetString("UserEmail"));
                    imageBase64 = admin?.ProfileImageBase64;
                }
                else if (userRole == "Tutor")
                {
                    var tutor = await _firebaseService.GetUserByIdAsync(userId);
                    imageBase64 = tutor?.ProfileImageBase64;
                }
                else if (userRole == "Student")
                {
                    var student = await _firebaseService.GetUserByIdAsync(userId);
                    imageBase64 = student?.ProfileImageBase64;
                }
            }

            // Fallback to generic
            if (string.IsNullOrEmpty(imageBase64))
            {
                imageBase64 = Convert.ToBase64String(await System.IO.File.ReadAllBytesAsync(
                    Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/images/Generic_PlaceHolder.jpg")));
            }

            // Set ViewBag
            ViewBag.ProfileImage = $"data:image/jpeg;base64,{imageBase64}";
        }

        [HttpGet]
        public async Task<IActionResult> Rates()
        {
            // Get all tutors
            var tutors = await _firebaseService.GetAllTutorsAsync();

            // Get all tutor profiles from Firestore
            var tutorProfilesSnapshot = await _firebaseService.FirestoreDb
                .Collection("TutorProfiles")
                .GetSnapshotAsync();

            // Safely build dictionary, ignoring duplicates
            var tutorProfiles = tutorProfilesSnapshot.Documents
                .Select(d => d.ConvertTo<TutorProfile>())
                .Where(p => !string.IsNullOrEmpty(p.UserId))
                .GroupBy(p => p.UserId)     // group by UserId
                .Select(g => g.First())     // pick first if duplicates exist
                .ToDictionary(
                    p => p.UserId,
                    p => new
                    {
                        OneOnOneHourlyRate = p.OneOnOneHourlyRate,
                        GroupHourlyRate = p.GroupHourlyRate
                    }
                );

            // Merge rates into Register objects
            foreach (var tutor in tutors)
            {
                if (tutorProfiles.TryGetValue(tutor.UserId, out var rates))
                {
                    tutor.OneOnOneHourlyRate = rates.OneOnOneHourlyRate;
                    tutor.GroupHourlyRate = rates.GroupHourlyRate;
                }
                else
                {
                    tutor.OneOnOneHourlyRate = 100; // default
                    tutor.GroupHourlyRate = 100;     // default
                }
            }

            var model = new UsersViewModel
            {
                Tutors = tutors
            };

            return View(model);
        }


        [HttpPost]
        public async Task<IActionResult> UpdateRates(UsersViewModel model)
        {
            if (model?.Tutors == null || !model.Tutors.Any())
            {
                TempData["Message"] = "No tutors to update.";
                return RedirectToAction("Rates");
            }

            foreach (var tutor in model.Tutors)
            {
                // Get the tutor profile (or create new if missing)
                var profile = await _tutorService.GetTutorProfileAsync(tutor.UserId)
                              ?? new TutorProfile { UserId = tutor.UserId };

                // Update rates
                profile.OneOnOneHourlyRate = tutor.OneOnOneHourlyRate;
                profile.GroupHourlyRate = tutor.GroupHourlyRate;

                // Save back to Firestore
                await _tutorService.AddOrUpdateTutorProfileAsync(profile);
            }

            TempData["Message"] = "Tutor rates updated successfully!";
            return RedirectToAction("Rates");
        }


    }
}
