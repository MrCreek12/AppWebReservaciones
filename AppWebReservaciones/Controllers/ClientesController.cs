using AppWebMercantes.Models;
using AppWebReservaciones.Models.Dtos;
using AppWebReservaciones.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System;
using System.Linq;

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

        private void EnsureFirstAndLast(ClientDto c)
        {
            if (c == null) return;

            // If Name provided but FirstName/LastName empty, split Name
            if (!string.IsNullOrWhiteSpace(c.Name) && string.IsNullOrWhiteSpace(c.FirstName))
            {
                var parts = c.Name.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length > 1)
                {
                    c.FirstName = parts[0];
                    c.LastName = string.Join(' ', parts.Skip(1));
                }
                else
                {
                    c.FirstName = parts[0];
                    // if API requires LastName, duplicate the single name to LastName
                    if (string.IsNullOrWhiteSpace(c.LastName))
                        c.LastName = parts[0];
                }
            }

            // If FirstName provided but LastName empty, try to split FirstName if it contains spaces
            if (!string.IsNullOrWhiteSpace(c.FirstName) && string.IsNullOrWhiteSpace(c.LastName) && c.FirstName.Contains(' '))
            {
                var parts = c.FirstName.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
                c.FirstName = parts[0];
                c.LastName = string.Join(' ', parts.Skip(1));
            }

            // As a last resort, if LastName still empty, set it equal to FirstName to satisfy API that requires it
            if (string.IsNullOrWhiteSpace(c.LastName))
            {
                c.LastName = c.FirstName ?? string.Empty;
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
                LastName = vm.LastName,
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
            // Sincronizar propiedades - asegurarse de que no estén vacías
            if (!string.IsNullOrWhiteSpace(temp.Cedula) && string.IsNullOrWhiteSpace(temp.NationalId))
                temp.NationalId = temp.Cedula;
            else if (string.IsNullOrWhiteSpace(temp.Cedula) && !string.IsNullOrWhiteSpace(temp.NationalId))
                temp.Cedula = temp.NationalId;
            
            if (!string.IsNullOrWhiteSpace(temp.Name) && string.IsNullOrWhiteSpace(temp.FirstName))
                temp.FirstName = temp.Name;
            else if (string.IsNullOrWhiteSpace(temp.Name) && !string.IsNullOrWhiteSpace(temp.FirstName))
                temp.Name = temp.FirstName;

            // Validar manualmente los campos requeridos
            if (string.IsNullOrWhiteSpace(temp.NationalId))
                ModelState.AddModelError("Cedula", "La cédula es obligatoria");
            
            if (string.IsNullOrWhiteSpace(temp.FirstName))
                ModelState.AddModelError("Name", "El nombre es obligatorio");

            if (string.IsNullOrWhiteSpace(temp.LastName))
                ModelState.AddModelError("LastName", "El apellido es obligatorio");

            if (!ModelState.IsValid)
                return View(temp);

            client.DefaultRequestHeaders.Authorization = AutorizacionToken();

            var res = await client.PutAsJsonAsync($"/api/clientes/update/{temp.Client_id}", temp);
            if (res.IsSuccessStatusCode)
            {
                TempData["Message"] = "Cliente actualizado correctamente.";
                return RedirectToAction("Index");
            }

            await ProcessErrorResponseAsync(res);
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
            {
                TempData["Message"] = "Cliente eliminado correctamente.";
                return RedirectToAction("Index");
            }

            await ProcessErrorResponseAsync(response);
            
            // Volver a cargar el cliente para mostrar los errores en la vista
            ClientDto cliente = null;
            HttpResponseMessage getResponse = await client.GetAsync($"/api/clientes/get/{id}");
            if (getResponse.IsSuccessStatusCode)
            {
                var resultado = await getResponse.Content.ReadAsStringAsync();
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

            return View("Delete", cliente);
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

        private async Task ProcessErrorResponseAsync(HttpResponseMessage response)
        {
            string content = await response.Content.ReadAsStringAsync();

            if (string.IsNullOrWhiteSpace(content))
            {
                ModelState.AddModelError(string.Empty, $"Error: {response.ReasonPhrase} (Status {((int)response.StatusCode)})");
                return;
            }

            try
            {
                var token = JToken.Parse(content);

                // If it's a validation errors object: { "errors": { "Name": ["..."], ... } }
                if (token.Type == JTokenType.Object && token["errors"] != null)
                {
                    var errors = token["errors"] as JObject;
                    foreach (var prop in errors.Properties())
                    {
                        var array = prop.Value as JArray;
                        if (array != null)
                        {
                            foreach (var item in array)
                            {
                                ModelState.AddModelError(prop.Name, item.ToString());
                            }
                        }
                    }
                    return;
                }

                // If it's ProblemDetails-like { "title": "...", "detail": "..." }
                if (token.Type == JTokenType.Object && (token["detail"] != null || token["title"] != null))
                {
                    var title = token["title"]?.ToString();
                    var detail = token["detail"]?.ToString();
                    var message = !string.IsNullOrWhiteSpace(detail) ? detail : title;
                    ModelState.AddModelError(string.Empty, message + $" (Status {((int)response.StatusCode)})");
                    return;
                }

                // If it's an array of strings or objects
                if (token.Type == JTokenType.Array)
                {
                    foreach (var item in token)
                    {
                        if (item.Type == JTokenType.String)
                            ModelState.AddModelError(string.Empty, item.ToString());
                        else if (item["message"] != null)
                            ModelState.AddModelError(string.Empty, item["message"].ToString());
                    }
                    return;
                }

                // If it's a simple object with message
                if (token.Type == JTokenType.Object && token["message"] != null)
                {
                    ModelState.AddModelError(string.Empty, token["message"].ToString());
                    return;
                }

                // Fallback: add raw content
                ModelState.AddModelError(string.Empty, content);
            }
            catch (JsonReaderException)
            {
                // Not JSON, add raw content
                ModelState.AddModelError(string.Empty, content);
            }
        }
    }
}
