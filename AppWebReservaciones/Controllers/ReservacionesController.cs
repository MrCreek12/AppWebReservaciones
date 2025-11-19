using AppWebMercantes.Models;
using AppWebReservaciones.Models.Dtos;
using AppWebReservaciones.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Linq;
using System.Collections.Generic;
using AppWebReservaciones.Services;

namespace AppWebReservaciones.Controllers
{
    public class ReservacionesController : Controller
    {
        private ReservacionesAPI api;
        private HttpClient client;
        private readonly ILogger<ReservacionesController> _logger;
        private readonly IEmailService _emailService;
        private readonly IPdfService _pdfService;

        public ReservacionesController(ILogger<ReservacionesController> logger, IEmailService emailService, IPdfService pdfService)
        {
            api = new ReservacionesAPI();
            client = api.Iniciar();
            _logger = logger;
            _emailService = emailService;
            _pdfService = pdfService;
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
            vm.NumberOfPeople = 1;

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
                numberOfPeople = vm.NumberOfPeople,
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
                // --- GENERAR PDF Y ENVIAR CORREO ---
                try
                {
                    // Aquí deberías obtener los datos completos de la reservación recién creada
                    // (por ejemplo, llamando a la API para obtener el detalle por ID)
                    // Suponiendo que la respuesta contiene el ID:
                    int reservationId = 0;
                    var obj = Newtonsoft.Json.Linq.JObject.Parse(content);
                    if (obj["reservation_id"] != null)
                        reservationId = (int)obj["reservation_id"];
                    // Si no, deberás ajustar cómo obtienes el ID

                    // Obtener detalles completos de la reservación
                    ReservationDto reserv = null;
                    if (reservationId > 0)
                    {
                        var respDet = await client.GetAsync($"/api/reservaciones/get/{reservationId}");
                        if (respDet.IsSuccessStatusCode)
                        {
                            var resultado = await respDet.Content.ReadAsStringAsync();
                            reserv = Newtonsoft.Json.JsonConvert.DeserializeObject<ReservationDto>(resultado);
                        }
                    }

                    if (reserv != null && !string.IsNullOrWhiteSpace(clientObj.Email))
                    {
                        // Mapear a InvoiceDataDto
                        var invoiceData = new InvoiceDataDto
                        {
                            Company = new CompanyInfo { Name = "BeachSA", Address = "", Phone = "", Email = "", Website = "" },
                            Client = new ClientInfo
                            {
                                Client_id = clientObj.Client_id,
                                NationalId = clientObj.NationalId,
                                FirstName = clientObj.FirstName,
                                LastName = clientObj.LastName,
                                FullName = clientObj.Name,
                                Email = clientObj.Email,
                                Phone = clientObj.Phone,
                                Address = clientObj.Address
                            },
                            Reservation = new ReservationInfo
                            {
                                Reservation_id = reserv.Reservation_id,
                                ReservationDate = reserv.ReservationDate,
                                CheckIn = reserv.CheckIn,
                                CheckOut = reserv.CheckOut,
                                Nights = reserv.Nights,
                                PackageName = reserv.Package?.Name,
                                PackageDescription = reserv.Package?.Description,
                                PackageCategory = "",
                                PackageBasePrice = reserv.Package?.BasePrice ?? 0
                            },
                            Financial = new FinancialBreakdown
                            {
                                Subtotal = reserv.Subtotal,
                                DiscountPercentage = 0, // Ajustar si tienes este dato
                                DiscountAmount = reserv.Discount,
                                SubtotalAfterDiscount = reserv.Subtotal - reserv.Discount,
                                TaxRate = 13, // Ajustar si tienes este dato
                                TaxAmount = reserv.Tax,
                                TotalCRC = reserv.TotalCRC,
                                ExchangeRate = reserv.ExchangeRate,
                                TotalUSD = reserv.TotalUSD
                            },
                            Payment = new PaymentInfo
                            {
                                PaymentMethod = reserv.PaymentMethod,
                                CheckNumber = reserv.CheckNumber,
                                BankName = reserv.BankName
                            },
                            Metadata = new InvoiceMetadata
                            {
                                IssueDate = DateTime.Now,
                                InvoiceNumber = $"R-{reserv.Reservation_id}",
                                ProcessedByUserId = reserv.User_id
                            }
                        };

                        var pdfBytes = _pdfService.GenerateReservationPdf(invoiceData);
                        var subject = $"Confirmación de reservación #{reserv.Reservation_id}";
                        var htmlBody = $"<p>Estimado/a {clientObj.Name},<br/>Adjuntamos el comprobante de su reservación.</p>";
                        await _emailService.SendEmailWithAttachmentAsync(clientObj.Email, subject, htmlBody, pdfBytes, $"Reserva_{reserv.Reservation_id}.pdf");
                        TempData["Message"] = "Reservación creada y correo enviado correctamente.";
                    }
                    else
                    {
                        TempData["Message"] = "Reservación creada, pero no se pudo enviar el correo (datos incompletos).";
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error al generar PDF o enviar correo");
                    TempData["Message"] = "Reservación creada, pero ocurrió un error al enviar el correo: " + ex.Message;
                }
                // --- FIN PDF Y CORREO ---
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
            {
                TempData["Message"] = "Reservación eliminada correctamente.";
                return RedirectToAction("Index");
            }

            await ProcessErrorResponseAsync(response);

            // Volver a cargar la reservación para mostrar los errores en la vista
            ReservationDto reserv = null;
            HttpResponseMessage getResponse = await client.GetAsync($"/api/reservaciones/get/{id}");
            if (getResponse.IsSuccessStatusCode)
            {
                var resultado = await getResponse.Content.ReadAsStringAsync();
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
            }

            return View("Delete", reserv);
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
                var token = Newtonsoft.Json.Linq.JToken.Parse(content);

                // If it's a validation errors object: { "errors": { "Name": ["..."], ... } }
                if (token.Type == Newtonsoft.Json.Linq.JTokenType.Object && token["errors"] != null)
                {
                    var errors = token["errors"] as Newtonsoft.Json.Linq.JObject;
                    foreach (var prop in errors.Properties())
                    {
                        var array = prop.Value as Newtonsoft.Json.Linq.JArray;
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
                if (token.Type == Newtonsoft.Json.Linq.JTokenType.Object && (token["detail"] != null || token["title"] != null))
                {
                    var title = token["title"]?.ToString();
                    var detail = token["detail"]?.ToString();
                    var message = !string.IsNullOrWhiteSpace(detail) ? detail : title;
                    ModelState.AddModelError(string.Empty, message + $" (Status {((int)response.StatusCode)})");
                    return;
                }

                // If it's an array of strings or objects
                if (token.Type == Newtonsoft.Json.Linq.JTokenType.Array)
                {
                    foreach (var item in token)
                    {
                        if (item.Type == Newtonsoft.Json.Linq.JTokenType.String)
                            ModelState.AddModelError(string.Empty, item.ToString());
                        else if (item["message"] != null)
                            ModelState.AddModelError(string.Empty, item["message"].ToString());
                    }
                    return;
                }

                // If it's a simple object with message
                if (token.Type == Newtonsoft.Json.Linq.JTokenType.Object && token["message"] != null)
                {
                    ModelState.AddModelError(string.Empty, token["message"].ToString());
                    return;
                }

                // Fallback: add raw content
                ModelState.AddModelError(string.Empty, content);
            }
            catch (Newtonsoft.Json.JsonReaderException)
            {
                // Not JSON, add raw content
                ModelState.AddModelError(string.Empty, content);
            }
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
