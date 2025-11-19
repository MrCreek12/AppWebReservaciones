using AppWebMercantes.Models;
using AppWebReservaciones.Models.Dtos;
using AppWebReservaciones.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace AppWebReservaciones.Controllers
{
    public class ClientesController : Controller
    {
        private ReservacionesAPI api;
        private HttpClient client;
        private readonly ILogger<ClientesController> _logger;

        public ClientesController(ILogger<ClientesController> logger)
        {
            api = new ReservacionesAPI();
            client = api.Iniciar();
            _logger = logger;
        }

        private void NormalizeClient(ClientDto c)
        {
            if (c == null) return;
            if (string.IsNullOrWhiteSpace(c.Cedula) && !string.IsNullOrWhiteSpace(c.NationalId))
                c.Cedula = c.NationalId;
            if (string.IsNullOrWhiteSpace(c.Name))
            {
                if (!string.IsNullOrWhiteSpace(c.FirstName) || !string.IsNullOrWhiteSpace(c.LastName))
                    c.Name = string.Join(" ", new[] { c.FirstName, c.LastName }.Where(s => !string.IsNullOrWhiteSpace(s)));
            }
        }

        public async Task<IActionResult> Index(string buscar)
        {
            client.DefaultRequestHeaders.Authorization = AutorizacionToken();
            List<ClientDto> lista = new List<ClientDto>();
            HttpResponseMessage response;

            if (string.IsNullOrWhiteSpace(buscar))
            {
                response = await client.GetAsync("/api/clientes/list");
            }
            else
            {
                var q = Uri.EscapeDataString(buscar);
                response = await client.GetAsync($"/api/clientes/search?pNombre={q}");
            }

            if (response.IsSuccessStatusCode)
            {
                var resultado = await response.Content.ReadAsStringAsync();
                ViewBag.ApiRaw = resultado; // for debugging
                lista = JsonConvert.DeserializeObject<List<ClientDto>>(resultado);
                if (lista != null)
                {
                    foreach (var c in lista)
                        NormalizeClient(c);
                }
            }

            return View(lista);
        }

        [HttpGet]
        public IActionResult Save()
        {
            // return view model for create
            return View(new CreateClientViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Save(CreateClientViewModel vm)
        {
            if (!ModelState.IsValid)
                return View(vm);

            client.DefaultRequestHeaders.Authorization = AutorizacionToken();

            var temp = new ClientDto
            {
                // Map our viewmodel to the API expected fields
                NationalId = vm.Cedula,
                FirstName = vm.Name,
                LastName = "",
                Phone = vm.Phone,
                Email = vm.Email,
                Address = vm.Address
            };

            HttpResponseMessage res;
            try
            {
                var payload = JsonConvert.SerializeObject(temp);
                _logger.LogInformation("Posting new client to API: {Payload}", payload);

                res = await client.PostAsJsonAsync("/api/clientes/create", temp);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error connecting to API while creating client");
                ModelState.AddModelError(string.Empty, "Error conectando con la API: " + ex.Message);
                return View(vm);
            }

            var content = await res.Content.ReadAsStringAsync();
            _logger.LogInformation("API response status: {Status}, content: {Content}", (int)res.StatusCode, content);

            if (res.IsSuccessStatusCode)
            {
                TempData["Message"] = "Cliente creado correctamente.";
                return RedirectToAction("Index");
            }

            if (res.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                // suggest login
                ModelState.AddModelError(string.Empty, "No autorizado. Inicia sesión.");
                TempData["ApiError"] = content;
                return View(vm);
            }

            ModelState.AddModelError(string.Empty, $"No se pudo crear el cliente. Status: {(int)res.StatusCode} - {res.ReasonPhrase}.");
            TempData["ApiError"] = content;
            return View(vm);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            client.DefaultRequestHeaders.Authorization = AutorizacionToken();

            ClientDto cliente = null;
            HttpResponseMessage response = await client.GetAsync($"/api/clientes/get/{id}");
            if (response.IsSuccessStatusCode)
            {
                var resultado = await response.Content.ReadAsStringAsync();
                ViewBag.ApiRaw = resultado; // debug
                var trimmed = resultado.TrimStart();
                if (trimmed.StartsWith("["))
                {
                    var list = JsonConvert.DeserializeObject<List<ClientDto>>(resultado);
                    cliente = list?.FirstOrDefault();
                }
                else
                {
                    cliente = JsonConvert.DeserializeObject<ClientDto>(resultado);
                }
                NormalizeClient(cliente);
            }

            return View(cliente);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(ClientDto temp)
        {
            client.DefaultRequestHeaders.Authorization = AutorizacionToken();

            var res = await client.PutAsJsonAsync($"/api/clientes/update/{temp.Client_id}", temp);
            if (res.IsSuccessStatusCode)
                return RedirectToAction("Index");

            return View(temp);
        }

        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            client.DefaultRequestHeaders.Authorization = AutorizacionToken();

            ClientDto cliente = null;
            HttpResponseMessage response = await client.GetAsync($"/api/clientes/get/{id}");
            if (response.IsSuccessStatusCode)
            {
                var resultado = await response.Content.ReadAsStringAsync();
                ViewBag.ApiRaw = resultado; // debug
                var trimmed = resultado.TrimStart();
                if (trimmed.StartsWith("["))
                {
                    var list = JsonConvert.DeserializeObject<List<ClientDto>>(resultado);
                    cliente = list?.FirstOrDefault();
                }
                else
                {
                    cliente = JsonConvert.DeserializeObject<ClientDto>(resultado);
                }
                NormalizeClient(cliente);
            }

            return View(cliente);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [ActionName("Delete")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            client.DefaultRequestHeaders.Authorization = AutorizacionToken();

            HttpResponseMessage response = await client.DeleteAsync($"/api/clientes/delete/{id}");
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

            ClientDto cliente = null;
            HttpResponseMessage response = await client.GetAsync($"/api/clientes/get/{id}");
            if (response.IsSuccessStatusCode)
            {
                var resultado = await response.Content.ReadAsStringAsync();
                ViewBag.ApiRaw = resultado; // debug
                var trimmed = resultado.TrimStart();
                if (trimmed.StartsWith("["))
                {
                    var list = JsonConvert.DeserializeObject<List<ClientDto>>(resultado);
                    cliente = list?.FirstOrDefault();
                }
                else
                {
                    cliente = JsonConvert.DeserializeObject<ClientDto>(resultado);
                }
                NormalizeClient(cliente);
            }

            return View(cliente);
        }
    }
}
