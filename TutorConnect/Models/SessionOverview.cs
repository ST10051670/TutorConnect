namespace TutorConnect.Models
{
    public class SessionOverview
    {
        public DateTime Time { get; set; }          // Start time of the session
        public string StudentName { get; set; }     // Full name of student
        public string TutorName { get; set; }       // Full name of tutor
        public string Status { get; set; }          // Pending, Completed, Cancelled
        public double Fee { get; set; }              // Price paid
    }
}

//wadepickett (2024).
//Part 4, add a model to an ASP.NET Core MVC app.
//Available at: https://learn.microsoft.com/en-us/aspnet/core/tutorials/first-mvc-app/adding-model?view=aspnetcore-9.0&tabs=visual-studio. (Accessed: 20 September 2025).‌