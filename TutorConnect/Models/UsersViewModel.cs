using Google.Cloud.Firestore;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System.ComponentModel.DataAnnotations;

namespace TutorConnect.Models
{
    public class UsersViewModel
    {
        public List<Register> Tutors { get; set; } = new();

        public List<Register> Students { get; set; } = new();
        public List<Register> Admins { get; set; } = new();
    }
}

//wadepickett (2024).
//Part 4, add a model to an ASP.NET Core MVC app.
//Available at: https://learn.microsoft.com/en-us/aspnet/core/tutorials/first-mvc-app/adding-model?view=aspnetcore-9.0&tabs=visual-studio. (Accessed: 20 September 2025).‌