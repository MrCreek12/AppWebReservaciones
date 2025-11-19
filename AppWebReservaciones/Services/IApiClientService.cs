using System.Net.Http;
using System.Threading.Tasks;

namespace AppWebReservaciones.Services
{
    public interface IApiClientService
    {
        Task<T> GetAsync<T>(string clientName, string url);
        Task<HttpResponseMessage> PostAsync(string clientName, string url, object payload);
    }
}
