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

        [HttpGet]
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
                response = await client.GetAsync($"/api/clientes/search?q={q}");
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
        public async Task<IActionResult> ImportClientByCedula(string cedula)
        {
            // Este método ya no se usa, pero lo dejamos por compatibilidad
            if (string.IsNullOrWhiteSpace(cedula))
            {
                return Json(new { success = false, message = "Por favor ingresa una cédula" });
            }

            client.DefaultRequestHeaders.Authorization = AutorizacionToken();

            try
            {
                // Llamar directamente a import del API
                var contentReq = new StringContent(string.Empty, System.Text.Encoding.UTF8, "application/json");
                var response = await client.PostAsync($"/api/clientes/import/{Uri.EscapeDataString(cedula)}", contentReq);
                var content = await response.Content.ReadAsStringAsync();

                _logger.LogInformation("ImportClientByCedula response: Status={Status}, Content={Content}", (int)response.StatusCode, content);

                if (response.IsSuccessStatusCode)
                {
                    // Parsear la respuesta exitosa del API
                    var responseObj = JsonConvert.DeserializeObject<dynamic>(content);
                    
                    ClientDto clientData = null;
                    try
                    {
                        clientData = JsonConvert.DeserializeObject<ClientDto>(responseObj?.Cliente?.ToString() ?? content);
                    }
                    catch
                    {
                        clientData = JsonConvert.DeserializeObject<ClientDto>(content);
                    }

                    if (clientData == null)
                    {
                        _logger.LogWarning("ClientDto is null after deserialization. Response: {Content}", content);
                        return Json(new 
                        { 
                            success = false, 
                            message = "Error: No se pudo extraer la información del cliente"
                        });
                    }

                    NormalizeClient(clientData);
                    
                    // Retornar datos del cliente encontrado para que el usuario complete email, phone y address
                    return Json(new 
                    { 
                        success = true, 
                        message = "Cliente encontrado en GoMeta",
                        data = clientData,
                        requiresCompletion = true
                    });
                }
                else if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
                {
                    return Json(new 
                    { 
                        success = false, 
                        message = "La cédula no se encontró en GoMeta. Verifica el número e intenta de nuevo.",
                        notFound = true
                    });
                }
                else if (response.StatusCode == System.Net.HttpStatusCode.BadRequest)
                {
                    // Probablemente el cliente ya existe
                    return Json(new 
                    { 
                        success = false, 
                        message = "El cliente ya existe en el sistema",
                        alreadyExists = true
                    });
                }
                else
                {
                    _logger.LogWarning("Import failed. Status: {Status}, Content: {Content}", (int)response.StatusCode, content);
                    return Json(new 
                    { 
                        success = false, 
                        message = $"Error al consultar GoMeta: {response.ReasonPhrase}"
                    });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error importing client by cedula");
                return Json(new 
                { 
                    success = false, 
                    message = "Error al buscar la cédula: " + ex.Message
                });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Save(CreateClientViewModel vm, string command)
        {
            // Si el usuario hizo clic en "Buscar" en lugar de "Guardar"
            if (command == "search")
            {
                return await SearchClientByCedula(vm.SearchCedula);
            }

            // Validación normal para guardar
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

        private async Task<IActionResult> SearchClientByCedula(string cedula)
        {
            if (string.IsNullOrWhiteSpace(cedula))
            {
                var vmError = new CreateClientViewModel { SearchMessage = "Por favor ingresa una cédula" };
                return View("Save", vmError);
            }

            client.DefaultRequestHeaders.Authorization = AutorizacionToken();

            try
            {
                // Llamar directamente a import del API
                var contentReq = new StringContent(string.Empty, System.Text.Encoding.UTF8, "application/json");
                var response = await client.PostAsync($"/api/clientes/import/{Uri.EscapeDataString(cedula)}", contentReq);
                var content = await response.Content.ReadAsStringAsync();

                _logger.LogInformation("SearchClientByCedula response: Status={Status}, Content={Content}", (int)response.StatusCode, content);

                var vmResult = new CreateClientViewModel { SearchCedula = cedula };

                if (response.IsSuccessStatusCode)
                {
                    // Parsear la respuesta exitosa del API
                    var responseObj = JsonConvert.DeserializeObject<dynamic>(content);
                    
                    ClientDto clientData = null;
                    try
                    {
                        clientData = JsonConvert.DeserializeObject<ClientDto>(responseObj?.Cliente?.ToString() ?? content);
                    }
                    catch
                    {
                        clientData = JsonConvert.DeserializeObject<ClientDto>(content);
                    }

                    if (clientData == null)
                    {
                        _logger.LogWarning("ClientDto is null after deserialization. Response: {Content}", content);
                        vmResult.SearchMessage = "Error: No se pudo extraer la información del cliente";
                        return View("Save", vmResult);
                    }

                    NormalizeClient(clientData);
                    
                    // Guardar mensaje en TempData para mostrar en Index
                    TempData["SuccessMessage"] = $"¡Cliente encontrado en GoMeta! Se ha creado un nuevo cliente con los datos de {clientData.FirstName} {clientData.LastName}. Por favor, edítalo para completar la información.";
                    TempData["NewClientName"] = $"{clientData.FirstName} {clientData.LastName}";
                    TempData["NewClientCedula"] = clientData.NationalId ?? clientData.Cedula ?? cedula;

                    return RedirectToAction("Index");
                }
                else if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
                {
                    vmResult.SearchMessage = "La cédula no se encontró en GoMeta. Verifica el número e intenta de nuevo.";
                    return View("Save", vmResult);
                }
                else if (response.StatusCode == System.Net.HttpStatusCode.BadRequest)
                {
                    vmResult.SearchMessage = "El cliente ya existe en el sistema";
                    return View("Save", vmResult);
                }
                else
                {
                    _logger.LogWarning("Import failed. Status: {Status}, Content: {Content}", (int)response.StatusCode, content);
                    vmResult.SearchMessage = $"Error al consultar GoMeta: {response.ReasonPhrase}";
                    return View("Save", vmResult);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error searching client by cedula");
                var vmError = new CreateClientViewModel { SearchMessage = "Error al buscar la cédula: " + ex.Message };
                return View("Save", vmError);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveImportedClient(ClientDto clientDto)
        {
            // Este método ya no se usa, pero lo dejamos por compatibilidad
            if (clientDto == null || string.IsNullOrWhiteSpace(clientDto.NationalId))
            {
                return Json(new { success = false, message = "Datos inválidos del cliente" });
            }

            client.DefaultRequestHeaders.Authorization = AutorizacionToken();

            try
            {
                _logger.LogInformation("Saving imported client: {NationalId}", clientDto.NationalId);

                // Crear el cliente usando el endpoint create del API
                var res = await client.PostAsJsonAsync("/api/clientes/create", clientDto);
                var content = await res.Content.ReadAsStringAsync();

                _logger.LogInformation("API response status: {Status}, content: {Content}", (int)res.StatusCode, content);

                if (res.IsSuccessStatusCode)
                {
                    TempData["Message"] = "Cliente creado correctamente.";
                    return Json(new { success = true, redirectUrl = Url.Action("Index") });
                }
                else
                {
                    _logger.LogError("Error creating client: {Status} - {Content}", (int)res.StatusCode, content);
                    return Json(new 
                    { 
                        success = false, 
                        message = $"No se pudo guardar el cliente. {res.ReasonPhrase}"
                    });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error saving imported client");
                return Json(new 
                { 
                    success = false, 
                    message = "Error: " + ex.Message
                });
            }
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
