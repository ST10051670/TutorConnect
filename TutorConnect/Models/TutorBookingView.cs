using System.Collections.Generic;

namespace TutorConnect.Models
{
    public class TutorBookingView
    {
        public Register TutorRegister { get; set; }
        public TutorProfile TutorProfile { get; set; }
        public Dictionary<string, List<MergedSession>> WeeklyAvailabilityMerged { get; set; }
    }
}

//wadepickett (2024).
//Part 4, add a model to an ASP.NET Core MVC app.
//Available at: https://learn.microsoft.com/en-us/aspnet/core/tutorials/first-mvc-app/adding-model?view=aspnetcore-9.0&tabs=visual-studio. (Accessed: 20 September 2025).‌