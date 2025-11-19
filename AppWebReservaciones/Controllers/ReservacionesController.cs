using AppWebMercantes.Models;
using AppWebReservaciones.Models.Dtos;
using AppWebReservaciones.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Linq;
using System.Collections.Generic;

namespace AppWebReservaciones.Controllers
{
    public class ReservacionesController : Controller
    {
        private ReservacionesAPI api;
        private HttpClient client;
        private readonly ILogger<ReservacionesController> _logger;

        public ReservacionesController(ILogger<ReservacionesController> logger)
        {
            api = new ReservacionesAPI();
            client = api.Iniciar();
            _logger = logger;
        }

        private void NormalizeReservation(ReservationDto r)
        {
            if (r == null) return;
            // Normalize client
            if (r.Client != null)
            {
                if (string.IsNullOrWhiteSpace(r.Client.Name))
                {
                    if (!string.IsNullOrWhiteSpace(r.Client.FirstName) || !string.IsNullOrWhiteSpace(r.Client.LastName))
                        r.Client.Name = string.Join(" ", new[]{r.Client.FirstName, r.Client.LastName}.Where(s=>!string.IsNullOrWhiteSpace(s)));
                }
                if (string.IsNullOrWhiteSpace(r.Client.Cedula) && !string.IsNullOrWhiteSpace(r.Client.NationalId))
                    r.Client.Cedula = r.Client.NationalId;
            }

            // Normalize package
            if (r.Package != null)
            {
                if (string.IsNullOrWhiteSpace(r.Package.Name) && !string.IsNullOrWhiteSpace(r.Package.Description))
                    r.Package.Name = r.Package.Description;
            }
        }

        private async Task<ClientDto?> FetchClientAsync(int clientId)
        {
            try
            {
                var resp = await client.GetAsync($"/api/clientes/get/{clientId}");
                if (!resp.IsSuccessStatusCode) return null;
                var txt = await resp.Content.ReadAsStringAsync();
                var trimmed = txt.TrimStart();
                if (trimmed.StartsWith("["))
                {
                    var list = JsonConvert.DeserializeObject<List<ClientDto>>(txt);
                    var c = list?.FirstOrDefault();
                    return c;
                }
                return JsonConvert.DeserializeObject<ClientDto>(txt);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching client by id {ClientId}", clientId);
                return null;
            }
        }

        private async Task<ClientDto?> FetchClientByCedulaAsync(string cedula)
        {
            if (string.IsNullOrWhiteSpace(cedula)) return null;
            try
            {
                var resp = await client.GetAsync($"/api/clientes/bycedula/{Uri.EscapeDataString(cedula)}");
                if (!resp.IsSuccessStatusCode) return null;
                var txt = await resp.Content.ReadAsStringAsync();
                var trimmed = txt.TrimStart();
                if (trimmed.StartsWith("["))
                {
                    var list = JsonConvert.DeserializeObject<List<ClientDto>>(txt);
                    return list?.FirstOrDefault();
                }
                return JsonConvert.DeserializeObject<ClientDto>(txt);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching client by cedula {Cedula}", cedula);
                return null;
            }
        }

        private async Task<PackageDto?> FetchPackageAsync(int packageId)
        {
            try
            {
                var resp = await client.GetAsync($"/api/paquetes/get/{packageId}");
                if (!resp.IsSuccessStatusCode) return null;
                var txt = await resp.Content.ReadAsStringAsync();
                var trimmed = txt.TrimStart();
                if (trimmed.StartsWith("["))
                {
                    var list = JsonConvert.DeserializeObject<List<PackageDto>>(txt);
                    var p = list?.FirstOrDefault();
                    return p;
                }
                return JsonConvert.DeserializeObject<PackageDto>(txt);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching package by id {PackageId}", packageId);
                return null;
            }
        }

        public async Task<IActionResult> Index(string buscar)
        {
            client.DefaultRequestHeaders.Authorization = AutorizacionToken();
            List<ReservationDto> lista = new List<ReservationDto>();
            HttpResponseMessage response;

            if (string.IsNullOrWhiteSpace(buscar))
            {
                response = await client.GetAsync("/api/reservaciones/list");
            }
            else
            {
                var q = Uri.EscapeDataString(buscar);
                response = await client.GetAsync($"/api/reservaciones/search/descrip?pNombre={q}");
            }

            if (response.IsSuccessStatusCode)
            {
                var resultado = await response.Content.ReadAsStringAsync();
                lista = JsonConvert.DeserializeObject<List<ReservationDto>>(resultado);
                if (lista != null)
                {
                    foreach (var r in lista)
                    {
                        // if nested objects missing, try fetching by id
                        if (r.Client == null && r.Client_id > 0)
                        {
                            var c = await FetchClientAsync(r.Client_id);
                            if (c != null) r.Client = c;
                        }
                        if (r.Package == null && r.Package_id > 0)
                        {
                            var p = await FetchPackageAsync(r.Package_id);
                            if (p != null) r.Package = p;
                        }

                        NormalizeReservation(r);
                    }
                }
                ViewBag.ApiRaw = lista == null ? null : resultado;
            }

            return View(lista);
        }

        [HttpGet]
        public async Task<IActionResult> Save()
        {
            client.DefaultRequestHeaders.Authorization = AutorizacionToken();
            var vm = new CreateReservationViewModel();

            // Load packages for dropdown
            try
            {
                var resp = await client.GetAsync("/api/paquetes/list");
                if (resp.IsSuccessStatusCode)
                {
                    var txt = await resp.Content.ReadAsStringAsync();
                    vm.Paquetes = JsonConvert.DeserializeObject<List<PackageDto>>(txt);
                    ViewBag.ApiRaw = txt;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading packages for reservation save view");
                vm.Paquetes = new List<PackageDto>();
            }

            vm.CheckIn = DateTime.Today;
            vm.Nights = 1;

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Save(CreateReservationViewModel vm)
        {
            client.DefaultRequestHeaders.Authorization = AutorizacionToken();

            if (!ModelState.IsValid)
            {
                // reload packages
                var respPk = await client.GetAsync("/api/paquetes/list");
                if (respPk.IsSuccessStatusCode)
                {
                    var txt = await respPk.Content.ReadAsStringAsync();
                    vm.Paquetes = JsonConvert.DeserializeObject<List<PackageDto>>(txt);
                }
                return View(vm);
            }

            // Resolve client by cedula (national id)
            var clientObj = await FetchClientByCedulaAsync(vm.CedulaCliente);
            if (clientObj == null)
            {
                ModelState.AddModelError(string.Empty, "Cliente no encontrado. Crea o importa el cliente antes de reservar.");
                var respPk = await client.GetAsync("/api/paquetes/list");
                if (respPk.IsSuccessStatusCode)
                {
                    var txt = await respPk.Content.ReadAsStringAsync();
                    vm.Paquetes = JsonConvert.DeserializeObject<List<PackageDto>>(txt);
                }
                return View(vm);
            }

            // Get package for pricing
            var package = await FetchPackageAsync(vm.Package_id);

            // Attempt to get user id from claims/session
            int userId = 0;
            var claimUser = User?.FindFirst("user_id")?.Value;
            _logger.LogInformation("Attempting to get user_id from claims: {ClaimUserId}", claimUser ?? "NULL");
            
            if (!string.IsNullOrWhiteSpace(claimUser) && int.TryParse(claimUser, out var tmp))
            {
                userId = tmp;
                _logger.LogInformation("user_id from claims: {UserId}", userId);
            }
            
            var sessionUser = HttpContext.Session.GetString("user_id");
            _logger.LogInformation("Attempting to get user_id from session: {SessionUserId}", sessionUser ?? "NULL");
            
            if (userId == 0 && !string.IsNullOrWhiteSpace(sessionUser) && int.TryParse(sessionUser, out tmp))
            {
                userId = tmp;
                _logger.LogInformation("user_id from session: {UserId}", userId);
            }

            // Require authenticated user id to create reservation
            if (userId == 0)
            {
                _logger.LogWarning("Cannot create reservation: user_id is 0. User is authenticated: {IsAuthenticated}, Username: {Username}", 
                    User?.Identity?.IsAuthenticated, User?.Identity?.Name);
                
                // Log all available claims for debugging
                if (User?.Claims != null)
                {
                    _logger.LogInformation("Available claims:");
                    foreach (var claim in User.Claims)
                    {
                        _logger.LogInformation("  {Type}: {Value}", claim.Type, claim.Value);
                    }
                }
                
                // Log session keys
                _logger.LogInformation("Session keys: {Keys}", string.Join(", ", HttpContext.Session.Keys));
                
                ModelState.AddModelError(string.Empty, "?? Sesión desactualizada detectada.");
                ModelState.AddModelError(string.Empty, "Por favor, use el botón 'Logout' en la parte superior derecha y vuelva a iniciar sesión.");
                ModelState.AddModelError(string.Empty, "Esto actualizará su sesión con los permisos necesarios.");
                
                var respPk = await client.GetAsync("/api/paquetes/list");
                if (respPk.IsSuccessStatusCode)
                {
                    var txt = await respPk.Content.ReadAsStringAsync();
                    vm.Paquetes = JsonConvert.DeserializeObject<List<PackageDto>>(txt);
                }
                return View(vm);
            }

            _logger.LogInformation("Creating reservation with user_id: {UserId}", userId);

            // Build DTO values using only the required fields
            var dto = new
            {
                client_id = clientObj.Client_id,
                package_id = vm.Package_id,
                user_id = userId,
                checkIn = vm.CheckIn,
                checkOut = vm.CheckIn.AddDays(vm.Nights),
                nights = vm.Nights,
                paymentMethod = vm.PaymentMethod,
                checkNumber = vm.CheckNumber,
                bankName = vm.BankName
            };

            HttpResponseMessage res;
            try
            {
                _logger.LogInformation("Posting reservation to API: {Payload}", JsonConvert.SerializeObject(dto));
                res = await client.PostAsJsonAsync("/api/reservaciones/create", dto);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error posting reservation to API");
                ModelState.AddModelError(string.Empty, "Error conectando con la API: " + ex.Message);
                var respPk = await client.GetAsync("/api/paquetes/list");
                if (respPk.IsSuccessStatusCode)
                {
                    var txt = await respPk.Content.ReadAsStringAsync();
                    vm.Paquetes = JsonConvert.DeserializeObject<List<PackageDto>>(txt);
                }
                return View(vm);
            }

            var content = await res.Content.ReadAsStringAsync();
            _logger.LogInformation("Reservation API response: {Status} {Content}", (int)res.StatusCode, content);

            if (res.IsSuccessStatusCode)
            {
                TempData["Message"] = "Reservación creada correctamente.";
                return RedirectToAction("Index");
            }

            ModelState.AddModelError(string.Empty, $"No se pudo crear la reservación. Status: {(int)res.StatusCode} - {res.ReasonPhrase}. Detalles: {content}");

            // reload packages
            var respPk2 = await client.GetAsync("/api/paquetes/list");
            if (respPk2.IsSuccessStatusCode)
            {
                var txt = await respPk2.Content.ReadAsStringAsync();
                vm.Paquetes = JsonConvert.DeserializeObject<List<PackageDto>>(txt);
            }

            return View(vm);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            client.DefaultRequestHeaders.Authorization = AutorizacionToken();

            ReservationDto reserv = null;
            HttpResponseMessage response = await client.GetAsync($"/api/reservaciones/get/{id}");
            if (response.IsSuccessStatusCode)
            {
                var resultado = await response.Content.ReadAsStringAsync();
                var trimmed = resultado.TrimStart();
                if (trimmed.StartsWith("["))
                {
                    var list = JsonConvert.DeserializeObject<List<ReservationDto>>(resultado);
                    reserv = list?.FirstOrDefault();
                }
                else
                {
                    reserv = JsonConvert.DeserializeObject<ReservationDto>(resultado);
                }

                if (reserv != null)
                {
                    if (reserv.Client == null && reserv.Client_id > 0)
                        reserv.Client = await FetchClientAsync(reserv.Client_id);
                    if (reserv.Package == null && reserv.Package_id > 0)
                        reserv.Package = await FetchPackageAsync(reserv.Package_id);

                    NormalizeReservation(reserv);
                }

                ViewBag.ApiRaw = resultado;
            }

            return View(reserv);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(ReservationDto temp)
        {
            client.DefaultRequestHeaders.Authorization = AutorizacionToken();

            var res = await client.PutAsJsonAsync($"/api/reservaciones/update/{temp.Reservation_id}", temp);
            if (res.IsSuccessStatusCode)
                return RedirectToAction("Index");

            return View(temp);
        }

        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            client.DefaultRequestHeaders.Authorization = AutorizacionToken();

            ReservationDto reserv = null;
            HttpResponseMessage response = await client.GetAsync($"/api/reservaciones/get/{id}");
            if (response.IsSuccessStatusCode)
            {
                var resultado = await response.Content.ReadAsStringAsync();
                var trimmed = resultado.TrimStart();
                if (trimmed.StartsWith("["))
                {
                    var list = JsonConvert.DeserializeObject<List<ReservationDto>>(resultado);
                    reserv = list?.FirstOrDefault();
                }
                else
                {
                    reserv = JsonConvert.DeserializeObject<ReservationDto>(resultado);
                }

                if (reserv != null)
                {
                    if (reserv.Client == null && reserv.Client_id > 0)
                        reserv.Client = await FetchClientAsync(reserv.Client_id);
                    if (reserv.Package == null && reserv.Package_id > 0)
                        reserv.Package = await FetchPackageAsync(reserv.Package_id);

                    NormalizeReservation(reserv);
                }

                ViewBag.ApiRaw = resultado;
            }

            return View(reserv);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [ActionName("Delete")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            client.DefaultRequestHeaders.Authorization = AutorizacionToken();

            HttpResponseMessage response = await client.DeleteAsync($"/api/reservaciones/delete/{id}");
            if (response.IsSuccessStatusCode)
                return RedirectToAction("Index");

            return NotFound();
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            client.DefaultRequestHeaders.Authorization = AutorizacionToken();

            ReservationDto reserv = null;
            HttpResponseMessage response = await client.GetAsync($"/api/reservaciones/get/{id}");
            if (response.IsSuccessStatusCode)
            {
                var resultado = await response.Content.ReadAsStringAsync();
                var trimmed = resultado.TrimStart();
                if (trimmed.StartsWith("["))
                {
                    var list = JsonConvert.DeserializeObject<List<ReservationDto>>(resultado);
                    reserv = list?.FirstOrDefault();
                }
                else
                {
                    reserv = JsonConvert.DeserializeObject<ReservationDto>(resultado);
                }

                if (reserv != null)
                {
                    if (reserv.Client == null && reserv.Client_id > 0)
                        reserv.Client = await FetchClientAsync(reserv.Client_id);
                    if (reserv.Package == null && reserv.Package_id > 0)
                        reserv.Package = await FetchPackageAsync(reserv.Package_id);

                    NormalizeReservation(reserv);
                }

                ViewBag.ApiRaw = resultado;
            }

            return View(reserv);
        }

        [HttpGet]
        public async Task<IActionResult> Invoice(int id)
        {
            client.DefaultRequestHeaders.Authorization = AutorizacionToken();

            HttpResponseMessage response = await client.GetAsync($"/api/reservaciones/invoice/{id}");
            if (!response.IsSuccessStatusCode) return NotFound();

            var content = await response.Content.ReadAsStringAsync();
            ViewBag.Invoice = content;
            return View();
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
    }
}
