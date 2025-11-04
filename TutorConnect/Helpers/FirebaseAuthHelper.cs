using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace TutorConnect.Helpers
{
    public static class FirebaseAuthHelper
    {
        private static readonly HttpClient _client = new HttpClient();
        private static string _apiKey = "AIzaSyA_y3KaaoAZttYq8KeZBpkIPD-6QkPy2Eg"; 

        public class VerifyPasswordResponse
        {
            public string idToken { get; set; }
            public string localId { get; set; }
            public string email { get; set; }
        }

        //wadepickett (2024).
        //Part 4, add a model to an ASP.NET Core MVC app.
        //Available at: https://learn.microsoft.com/en-us/aspnet/core/tutorials/first-mvc-app/adding-model?view=aspnetcore-9.0&tabs=visual-studio. (Accessed: 20 September 2025).‌

        public static async Task<VerifyPasswordResponse?> VerifyPasswordAsync(string email, string password)
        {
            var payload = new
            {
                email,
                password,
                returnSecureToken = true
            };

            var jsonPayload = JsonSerializer.Serialize(payload);
            var response = await _client.PostAsync(
                $"https://identitytoolkit.googleapis.com/v1/accounts:signInWithPassword?key={_apiKey}",
                new StringContent(jsonPayload, Encoding.UTF8, "application/json")
            );

            if (!response.IsSuccessStatusCode)
                return null;

            var content = await response.Content.ReadAsStringAsync();
            return JsonSerializer.Deserialize<VerifyPasswordResponse>(content);
        }
    }
}
