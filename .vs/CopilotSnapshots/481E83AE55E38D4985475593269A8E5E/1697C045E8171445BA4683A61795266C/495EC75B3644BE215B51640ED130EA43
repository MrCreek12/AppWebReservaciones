using Newtonsoft.Json.Linq;
using System.Text;

namespace AppWebReservaciones.Services
{
    public class AuthService : IAuthService
    {
        private readonly IHttpClientFactory _httpFactory;

        public AuthService(IHttpClientFactory httpFactory)
        {
            _httpFactory = httpFactory;
        }

        public async Task<string?> LoginAsync(string username, string password)
        {
            var client = _httpFactory.CreateClient("security");

            // 🔥 Aquí es donde DEBES cambiarlo
            var payload = new
            {
                emailOrUsername = username,
                password = password
            };

            var content = new StringContent(
                Newtonsoft.Json.JsonConvert.SerializeObject(payload),
                Encoding.UTF8,
                "application/json"
            );

            var res = await client.PostAsync("/api/auth/login", content);

            if (!res.IsSuccessStatusCode)
                return null;

            var json = await res.Content.ReadAsStringAsync();
            var obj = JObject.Parse(json);

            return obj["token"]?.ToString();
        }
    }
}
