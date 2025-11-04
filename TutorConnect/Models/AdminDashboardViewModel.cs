using System;
using System.Collections.Generic;

namespace TutorConnect.Models
{
    public class AdminDashboardViewModel
    {
        public int TotalStudents { get; set; } = 0;
        public int TotalTutors { get; set; } = 0;
        public int SessionsToday { get; set; } = 0;
        public decimal RevenueToday { get; set; } = 0;
        public DateTime SelectedDate { get; set; } = DateTime.Today;

        public List<TutorStatsModel> TutorStats { get; set; } = new List<TutorStatsModel>();
        public List<SessionModel> SessionsForDate { get; set; } = new List<SessionModel>();
    }

    public class TutorStatsModel
    {
        public string UserId { get; set; }
        public string Name { get; set; }
        public string Email { get; set; }
        public double LoggedHours { get; set; } = 0;
        public decimal Revenue { get; set; } = 0;
        public int SessionsBooked { get; set; } = 0;
    }

    public class SessionModel
    {
        public DateTime Time { get; set; }
        public string StudentName { get; set; }
        public string TutorName { get; set; }
        public string Status { get; set; }
        public decimal Fee { get; set; } = 0;
    }
}

//wadepickett (2024).
//Part 4, add a model to an ASP.NET Core MVC app.
//Available at: https://learn.microsoft.com/en-us/aspnet/core/tutorials/first-mvc-app/adding-model?view=aspnetcore-9.0&tabs=visual-studio. (Accessed: 20 September 2025).‌