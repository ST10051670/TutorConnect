using System.Collections.Generic;

namespace TutorConnect.Models
{
    public class BookingViewModel
    {
        public Booking Booking { get; set; }
        public string StudentName { get; set; }
        public string StudentEmail { get; set; }

        public string TutorName { get; set; } 
        public string TutorEmail { get; set; }
    }

}

//wadepickett (2024).
//Part 4, add a model to an ASP.NET Core MVC app.
//Available at: https://learn.microsoft.com/en-us/aspnet/core/tutorials/first-mvc-app/adding-model?view=aspnetcore-9.0&tabs=visual-studio. (Accessed: 20 September 2025).‌