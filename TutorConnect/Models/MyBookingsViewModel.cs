using System.Collections.Generic;

namespace TutorConnect.Models
{
    public class MyBookingsViewModel
    {
        public List<BookingViewModel> UpcomingBookings { get; set; } = new List<BookingViewModel>();
        public List<BookingViewModel> PastBookings { get; set; } = new List<BookingViewModel>();
    }


}

//wadepickett (2024).
//Part 4, add a model to an ASP.NET Core MVC app.
//Available at: https://learn.microsoft.com/en-us/aspnet/core/tutorials/first-mvc-app/adding-model?view=aspnetcore-9.0&tabs=visual-studio. (Accessed: 20 September 2025).‌