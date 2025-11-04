using Google.Cloud.Firestore;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System.ComponentModel.DataAnnotations;

namespace TutorConnect.Models
{
    [FirestoreData]
    public class Register
    {
        [FirestoreProperty]
        [ValidateNever]
        public string UserId { get; set; }

        [FirestoreProperty]
        [Required(ErrorMessage = "Name is required.")]
        public string Name { get; set; }

        [FirestoreProperty]
        [Required(ErrorMessage = "Surname is required.")]
        public string Surname { get; set; }

        [FirestoreProperty]
        [Required(ErrorMessage = "Email is required.")]
        [EmailAddress(ErrorMessage = "Enter a valid email address.")]
        public string Email { get; set; }

        [FirestoreProperty]
        [Required(ErrorMessage = "Password is required.")]
        [DataType(DataType.Password)]
        public string Password { get; set; }

        [FirestoreProperty]
        [Required(ErrorMessage = "Phone number is required.")]
        [Phone(ErrorMessage = "Enter a valid phone number.")]
        public string PhoneNumber { get; set; }

        [FirestoreProperty]
        public string? Role { get; set; }

        [FirestoreProperty]
        public string? Qualifications { get; set; }

        [FirestoreProperty]
        public string? Expertise { get; set; }

        [FirestoreProperty]
        public string? ProfileImageBase64 { get; set; } = null;

        [FirestoreProperty]
        public double OneOnOneHourlyRate { get; set; } = 100;
        [FirestoreProperty]
        public double GroupHourlyRate { get; set; } = 100;
    }
}

//wadepickett (2024).
//Part 4, add a model to an ASP.NET Core MVC app.
//Available at: https://learn.microsoft.com/en-us/aspnet/core/tutorials/first-mvc-app/adding-model?view=aspnetcore-9.0&tabs=visual-studio. (Accessed: 20 September 2025).‌