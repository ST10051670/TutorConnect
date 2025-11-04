namespace TutorConnect.Models
{
    public class MergedSession
    {
        public string SessionId { get; set; } = Guid.NewGuid().ToString(); // unique session ID
        public string TutorId { get; set; } // link back to tutor
        public string Day { get; set; } // which day this session is on
        public int StartHour { get; set; }
        public int EndHour { get; set; }  // exclusive
        public bool IsGroup { get; set; }

        // Group session info
        public int MaxStudents { get; set; } = 1; // total slots
        public double GroupPricePerHour { get; set; }
        public double HourlyRate { get; set; }
        public int RegisteredStudents { get; set; } = 0; // number of students booked
    }
}

//wadepickett (2024).
//Part 4, add a model to an ASP.NET Core MVC app.
//Available at: https://learn.microsoft.com/en-us/aspnet/core/tutorials/first-mvc-app/adding-model?view=aspnetcore-9.0&tabs=visual-studio. (Accessed: 20 September 2025).‌