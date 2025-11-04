using FirebaseAdmin.Auth;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using TutorConnect.Helpers;
using TutorConnect.Models;
using TutorConnect.Services;

namespace TutorConnect.Controllers
{
    public class AccountController : Controller
    {
        private readonly FirebaseService _firebaseService;

        public AccountController(FirebaseService firebaseService)
        {
            _firebaseService = firebaseService;
        }

        #region Registration (Students / Tutors)

        [HttpGet]
        public IActionResult Register() => View();

        [HttpPost]
        public async Task<IActionResult> Register(Register model)
        {
            // Force everyone to be a Student
            model.Role = "Student";

            // Remove tutor-specific fields from validation
            model.Qualifications = null;
            model.Expertise = null;

            if (!ModelState.IsValid)
                return View(model);

            try
            {
                // Set default profile image
                string defaultImagePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/images/Generic_PlaceHolder.jpg");
                byte[] imageBytes = System.IO.File.ReadAllBytes(defaultImagePath);
                model.ProfileImageBase64 = Convert.ToBase64String(imageBytes);

                // Create user in Firebase Auth
                var userArgs = new UserRecordArgs
                {
                    Email = model.Email,
                    Password = model.Password,
                    DisplayName = $"{model.Name} {model.Surname}"
                };

                UserRecord userRecord;
                try
                {
                    userRecord = await FirebaseAuth.DefaultInstance.CreateUserAsync(userArgs);
                }
                catch (FirebaseAuthException ex) when (ex.AuthErrorCode == AuthErrorCode.EmailAlreadyExists)
                {
                    ModelState.AddModelError("", "Email is already in use.");
                    return View(model);
                }

                model.UserId = userRecord.Uid;

                // Save to Firestore
                var userData = new Dictionary<string, object>
        {
            { "UserId", model.UserId },
            { "Name", model.Name },
            { "Surname", model.Surname },
            { "Email", model.Email },
            { "PhoneNumber", model.PhoneNumber ?? "" },
            { "Role", model.Role },
            { "ProfileImageBase64", model.ProfileImageBase64 }
        };

                await _firebaseService.FirestoreDb
                    .Collection("Students")
                    .Document(model.UserId)
                    .SetAsync(userData);

                // Store session
                HttpContext.Session.SetString("UserEmail", model.Email);
                HttpContext.Session.SetString("UserName", model.Name);
                HttpContext.Session.SetString("UserRole", model.Role);
                HttpContext.Session.SetString("UserId", model.UserId);

                // Redirect to student dashboard
                return RedirectToAction("Dashboard", "Student");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", "Registration failed: " + ex.Message);
                return View(model);
            }
        }



        #endregion

        #region Login

        [HttpGet]
        public IActionResult Login() => View();

        [HttpPost]
        public async Task<IActionResult> Login(Login model)
        {
            if (!ModelState.IsValid)
                return View(model);

            try
            {
                // Verify password via Firebase Auth REST API or any helper you have
                var token = await FirebaseAuthHelper.VerifyPasswordAsync(model.Email, model.Password);
                if (token == null)
                {
                    ModelState.AddModelError("", "Invalid email or password.");
                    return View(model);
                }

                // Check Admin first
                var admin = await _firebaseService.GetAdminByEmailAsync(model.Email);
                if (admin != null)
                {
                    HttpContext.Session.SetString("UserEmail", admin.Email);
                    HttpContext.Session.SetString("UserName", admin.Name);
                    HttpContext.Session.SetString("UserRole", "Admin");
                    HttpContext.Session.SetString("UserId", admin.AdminId);

                    return RedirectToAction("Dashboard", "Admin");
                }

                // Check Tutor / Student
                var user = await _firebaseService.GetUserByEmailAsync(model.Email);
                if (user == null)
                {
                    ModelState.AddModelError("", "User not found.");
                    return View(model);
                }

                HttpContext.Session.SetString("UserEmail", user.Email);
                HttpContext.Session.SetString("UserName", user.Name);
                HttpContext.Session.SetString("UserRole", user.Role);
                HttpContext.Session.SetString("UserId", user.UserId);

                return RedirectToAction("Dashboard", user.Role == "Tutor" ? "Tutor" : "Student");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", "Login error: " + ex.Message);
                return View(model);
            }
        }

        //tdykstra (2023).
        //Session in ASP.NET Core. [online].
        //Available at: https://learn.microsoft.com/en-us/aspnet/core/fundamentals/app-state?view=aspnetcore-8.0. (Accessed: 20 September 2025).‌

        #endregion

        #region Logout

        [HttpPost]
        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Index", "Home");
        }

        #endregion
    }
}
