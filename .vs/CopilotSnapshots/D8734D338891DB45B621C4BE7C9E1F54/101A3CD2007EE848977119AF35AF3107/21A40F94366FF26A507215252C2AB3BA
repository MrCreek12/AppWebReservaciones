using Newtonsoft.Json.Linq;
using System.Text;

namespace AppWebReservaciones.Services
{
    public class AuthService : IAuthService
    {
        private readonly IHttpClientFactory _httpFactory;
        private readonly ILogger<AuthService> _logger;

        public AuthService(IHttpClientFactory httpFactory, ILogger<AuthService> logger)
        {
            _httpFactory = httpFactory;
            _logger = logger;
        }

        public async Task<string?> LoginAsync(string username, string password)
        {
            var client = _httpFactory.CreateClient("security");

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
            {
                var errorContent = await res.Content.ReadAsStringAsync();
                _logger.LogWarning("Login failed. Status: {Status}, Response: {Response}", 
                    res.StatusCode, errorContent);
                return null;
            }

            var json = await res.Content.ReadAsStringAsync();
            _logger.LogInformation("Login response: {Response}", json);
            
            var obj = JObject.Parse(json);

            // El API puede devolver el token en diferentes propiedades
            // Intentar extraer de varias posibles ubicaciones
            var token = obj["token"]?.ToString()
                     ?? obj["Token"]?.ToString()
                     ?? obj["JWT"]?.ToString()
                     ?? obj["jwt"]?.ToString();

            if (string.IsNullOrEmpty(token))
            {
                _logger.LogWarning("Token not found in response. Response structure: {Response}", json);
            }
            else
            {
                _logger.LogInformation("Token extracted successfully");
            }

            return token;
        }

        public string? ExtractUserIdFromToken(string token)
        {
            if (string.IsNullOrEmpty(token))
                return null;

            try
            {
                _logger.LogInformation("Attempting to extract user_id from token");
                
                // Decodificar el JWT (formato: header.payload.signature)
                var parts = token.Split('.');
                if (parts.Length != 3)
                {
                    _logger.LogWarning("Token does not have 3 parts. Parts count: {Count}", parts.Length);
                    return null;
                }

                // Decodificar el payload (segunda parte)
                var payload = parts[1];
                
                // Agregar padding si es necesario
                switch (payload.Length % 4)
                {
                    case 2: payload += "=="; break;
                    case 3: payload += "="; break;
                }

                var payloadBytes = Convert.FromBase64String(payload);
                var payloadJson = Encoding.UTF8.GetString(payloadBytes);
                _logger.LogInformation("Token payload: {Payload}", payloadJson);
                
                var payloadObj = JObject.Parse(payloadJson);

                // Intentar extraer user_id de diferentes posibles claims
                var userId = payloadObj["user_id"]?.ToString() 
                          ?? payloadObj["userId"]?.ToString()
                          ?? payloadObj["User_id"]?.ToString()
                          ?? payloadObj["sub"]?.ToString()
                          ?? payloadObj["nameid"]?.ToString()
                          ?? payloadObj["http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier"]?.ToString();

                if (string.IsNullOrEmpty(userId))
                {
                    _logger.LogWarning("user_id not found in token payload. Available claims: {Claims}", 
                        string.Join(", ", payloadObj.Properties().Select(p => p.Name)));
                }
                else
                {
                    _logger.LogInformation("user_id extracted: {UserId}", userId);
                }

                return userId;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error extracting user_id from token");
                return null;
            }
        }
    }
}
