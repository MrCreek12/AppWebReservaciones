using AppWebMercantes.Models;
using AppWebReservaciones.Models.Dtos;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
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
            if (!ModelState.IsValid)
            {
                // Los errores de validación se mostrarán en la vista por asp-validation-summary y asp-validation-for
                return View(temp);
            }

            try
            {
                client.DefaultRequestHeaders.Authorization = AutorizacionToken();
                var res = await client.PostAsJsonAsync("/api/paquetes/create", temp);

                if (res.IsSuccessStatusCode)
                {
                    TempData["Message"] = "Paquete creado correctamente.";
                    return RedirectToAction("Index");
                }

                // Procesar errores de la API y mostrarlos en la vista
                await ProcessErrorResponseAsync(res);
                // Si hay errores, agregarlos a TempData para mostrar en la vista
                var apiErrors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).ToList();
                if (apiErrors.Any())
                {
                    TempData["Error"] = string.Join("<br>", apiErrors);
                }
                return View(temp);
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Error al guardar el paquete: {ex.Message}";
                return View(temp);
            }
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
            if (!ModelState.IsValid)
            {
                // Los errores de validación se mostrarán en la vista por asp-validation-summary y asp-validation-for
                return View(temp);
            }

            try
            {
                client.DefaultRequestHeaders.Authorization = AutorizacionToken();
                var res = await client.PutAsJsonAsync($"/api/paquetes/update/{temp.Package_id}", temp);

                if (res.IsSuccessStatusCode)
                {
                    TempData["Message"] = "Paquete actualizado correctamente.";
                    return RedirectToAction("Index");
                }

                // Procesar errores de la API y mostrarlos en la vista
                await ProcessErrorResponseAsync(res);
                var apiErrors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).ToList();
                if (apiErrors.Any())
                {
                    TempData["Error"] = string.Join("<br>", apiErrors);
                }
                return View(temp);
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Error al actualizar el paquete: {ex.Message}";
                return View(temp);
            }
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
            try
            {
                client.DefaultRequestHeaders.Authorization = AutorizacionToken();
                HttpResponseMessage response = await client.DeleteAsync($"/api/paquetes/delete/{id}");
                if (response.IsSuccessStatusCode)
                {
                    TempData["Message"] = "Paquete eliminado correctamente.";
                    return RedirectToAction("Index");
                }

                await ProcessErrorResponseAsync(response);
                var apiErrors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).ToList();
                if (apiErrors.Any())
                {
                    TempData["Error"] = string.Join("<br>", apiErrors);
                }
                return RedirectToAction("Delete", new { id });
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Error al eliminar el paquete: {ex.Message}";
                return RedirectToAction("Delete", new { id });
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
