namespace TutorConnect.Models
{
    public class ReviewViewModel
    {
        public string BookingId { get; set; } = "";
        public string TutorId { get; set; } = "";
        public string TutorName { get; set; } = "";
        public string ReviewText { get; set; } = "";

        public int StarRating { get; set; } = 0;
    }
}

//wadepickett (2024).
//Part 4, add a model to an ASP.NET Core MVC app.
//Available at: https://learn.microsoft.com/en-us/aspnet/core/tutorials/first-mvc-app/adding-model?view=aspnetcore-9.0&tabs=visual-studio. (Accessed: 20 September 2025).‌