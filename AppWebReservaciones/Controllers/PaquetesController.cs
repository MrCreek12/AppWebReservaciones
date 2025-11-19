using AppWebMercantes.Models;
using AppWebReservaciones.Models.Dtos;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace AppWebReservaciones.Controllers
{
    public class PaquetesController : Controller
    {
        private ReservacionesAPI api;
        private HttpClient client;

        public PaquetesController()
        {
            api = new ReservacionesAPI();
            client = api.Iniciar();
        }

        public async Task<IActionResult> Index(string buscar)
        {
            client.DefaultRequestHeaders.Authorization = AutorizacionToken();
            List<PackageDto> lista = new List<PackageDto>();
            HttpResponseMessage response;

            if (string.IsNullOrWhiteSpace(buscar))
            {
                response = await client.GetAsync("/api/paquetes/list");
            }
            else
            {
                var q = Uri.EscapeDataString(buscar);
                response = await client.GetAsync($"/api/paquetes/search/descrip?pNombre={q}");
            }

            if (response.IsSuccessStatusCode)
            {
                var resultado = await response.Content.ReadAsStringAsync();
                lista = JsonConvert.DeserializeObject<List<PackageDto>>(resultado);
            }

            return View(lista);
        }

        [HttpGet]
        public IActionResult Save()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Save(PackageDto temp)
        {
            client.DefaultRequestHeaders.Authorization = AutorizacionToken();

            var res = await client.PostAsJsonAsync("/api/paquetes/create", temp);

            if (res.IsSuccessStatusCode)
                return RedirectToAction("Index");

            return View(temp);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            client.DefaultRequestHeaders.Authorization = AutorizacionToken();

            PackageDto paquete = null;
            HttpResponseMessage response = await client.GetAsync($"/api/paquetes/get/{id}");
            if (response.IsSuccessStatusCode)
            {
                var resultado = await response.Content.ReadAsStringAsync();
                var trimmed = resultado.TrimStart();
                if (trimmed.StartsWith("["))
                {
                    var list = JsonConvert.DeserializeObject<List<PackageDto>>(resultado);
                    paquete = list?.FirstOrDefault();
                }
                else
                {
                    paquete = JsonConvert.DeserializeObject<PackageDto>(resultado);
                }
            }

            return View(paquete);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(PackageDto temp)
        {
            client.DefaultRequestHeaders.Authorization = AutorizacionToken();

            var res = await client.PutAsJsonAsync($"/api/paquetes/update/{temp.Package_id}", temp);
            if (res.IsSuccessStatusCode)
                return RedirectToAction("Index");

            return View(temp);
        }

        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            client.DefaultRequestHeaders.Authorization = AutorizacionToken();

            PackageDto paquete = null;
            HttpResponseMessage response = await client.GetAsync($"/api/paquetes/get/{id}");
            if (response.IsSuccessStatusCode)
            {
                var resultado = await response.Content.ReadAsStringAsync();
                var trimmed = resultado.TrimStart();
                if (trimmed.StartsWith("["))
                {
                    var list = JsonConvert.DeserializeObject<List<PackageDto>>(resultado);
                    paquete = list?.FirstOrDefault();
                }
                else
                {
                    paquete = JsonConvert.DeserializeObject<PackageDto>(resultado);
                }
            }

            return View(paquete);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [ActionName("Delete")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            client.DefaultRequestHeaders.Authorization = AutorizacionToken();

            HttpResponseMessage response = await client.DeleteAsync($"/api/paquetes/delete/{id}");
            if (response.IsSuccessStatusCode)
                return RedirectToAction("Index");

            return NotFound();
        }

        private AuthenticationHeaderValue AutorizacionToken()
        {
            var token = HttpContext.Session.GetString("token");
            AuthenticationHeaderValue autorizacion = null;
            if (token != null)
            {
                if (token.Length >= 0)
                {
                    autorizacion = new AuthenticationHeaderValue("Bearer", token);
                }
            }
            return autorizacion;
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            client.DefaultRequestHeaders.Authorization = AutorizacionToken();

            PackageDto paquete = null;
            HttpResponseMessage response = await client.GetAsync($"/api/paquetes/get/{id}");
            if (response.IsSuccessStatusCode)
            {
                var resultado = await response.Content.ReadAsStringAsync();
                var trimmed = resultado.TrimStart();
                if (trimmed.StartsWith("["))
                {
                    var list = JsonConvert.DeserializeObject<List<PackageDto>>(resultado);
                    paquete = list?.FirstOrDefault();
                }
                else
                {
                    paquete = JsonConvert.DeserializeObject<PackageDto>(resultado);
                }
            }

            return View(paquete);
        }
    }
}
