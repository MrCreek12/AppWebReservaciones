using Microsoft.AspNetCore.Http;
using Newtonsoft.Json;
using System.Net;
using System.Net.Http.Headers;
using System.Text;

namespace AppWebReservaciones.Services
{
    public class ApiClientService : IApiClientService
    {
        private readonly IHttpClientFactory _factory;
        private readonly IHttpContextAccessor _httpContext;

        public ApiClientService(IHttpClientFactory factory, IHttpContextAccessor httpContext)
        {
            _factory = factory;
            _httpContext = httpContext;
        }

        private void AttachToken(HttpClient client)
        {
            var ctx = _httpContext.HttpContext;
            string token = ctx?.Session.GetString("JWToken");
            if (string.IsNullOrEmpty(token))
            {
                // chequeo en claims (si guardaste ahí)
                token = ctx?.User?.FindFirst("jwt")?.Value;
            }

            if (!string.IsNullOrEmpty(token))
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        public async Task<T> GetAsync<T>(string clientName, string url)
        {
            var client = _factory.CreateClient(clientName);
            AttachToken(client);
            var res = await client.GetAsync(url);
            if (res.StatusCode == HttpStatusCode.Unauthorized) throw new UnauthorizedAccessException();
            res.EnsureSuccessStatusCode();
            var json = await res.Content.ReadAsStringAsync();
            return JsonConvert.DeserializeObject<T>(json)!;
        }

        public async Task<HttpResponseMessage> PostAsync(string clientName, string url, object payload)
        {
            var client = _factory.CreateClient(clientName);
            AttachToken(client);
            var content = new StringContent(JsonConvert.SerializeObject(payload), Encoding.UTF8, "application/json");
            var res = await client.PostAsync(url, content);
            return res;
        }
    }
}
