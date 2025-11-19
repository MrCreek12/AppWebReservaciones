using AppWebReservaciones.Models.ViewModels;
using AppWebReservaciones.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using System.Security.Claims;

namespace AppWebReservaciones.Controllers
{
    public class AuthController : Controller
    {
        private readonly IAuthService _authService;
        private readonly ILogger<AuthController> _logger;

        public AuthController(IAuthService authService, ILogger<AuthController> logger)
        {
            _authService = authService;
            _logger = logger;
        }

        [HttpGet]
        public IActionResult Login()
        {
            return View(new LoginViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel vm)
        {
            if (!ModelState.IsValid)
                return View(vm);

            _logger.LogInformation("Attempting login for user: {Username}", vm.Username);

            var token = await _authService.LoginAsync(vm.Username, vm.Password);
            if (string.IsNullOrEmpty(token))
            {
                _logger.LogWarning("Login failed for user: {Username}", vm.Username);
                ModelState.AddModelError(string.Empty, "Usuario o contraseña inválidos");
                return View(vm);
            }

            _logger.LogInformation("Login successful for user: {Username}", vm.Username);

            // Extraer user_id del token JWT
            var userId = _authService.ExtractUserIdFromToken(token);

            if (string.IsNullOrEmpty(userId))
            {
                _logger.LogWarning("Could not extract user_id from token for user: {Username}", vm.Username);
            }
            else
            {
                _logger.LogInformation("Extracted user_id: {UserId} for user: {Username}", userId, vm.Username);
            }

            // Guardar token en cookie segura (para APIs u otros usos)
            var cookieOptions = new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Strict,
                Expires = DateTimeOffset.UtcNow.AddHours(8)
            };
            Response.Cookies.Append("JWToken", token, cookieOptions);

            // También guardar en sesión para compatibilidad con otros controladores
            HttpContext.Session.SetString("token", token);
            HttpContext.Session.SetString("JWToken", token);
            
            // Guardar user_id en sesión si se pudo extraer
            if (!string.IsNullOrEmpty(userId))
            {
                HttpContext.Session.SetString("user_id", userId);
                _logger.LogInformation("user_id saved to session: {UserId}", userId);
            }
            else
            {
                _logger.LogWarning("user_id not saved to session (could not extract from token)");
            }

            // Crear claims y principal para autenticación de la aplicación (cookie)
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.Name, vm.Username),
                new Claim("jwt", token)
            };

            // Agregar user_id a los claims si existe
            if (!string.IsNullOrEmpty(userId))
            {
                claims.Add(new Claim("user_id", userId));
                _logger.LogInformation("user_id added to claims: {UserId}", userId);
            }

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);

            var authProperties = new AuthenticationProperties
            {
                IsPersistent = true,
                ExpiresUtc = DateTimeOffset.UtcNow.AddHours(8)
            };

            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal, authProperties);

            _logger.LogInformation("Login completed successfully for user: {Username}", vm.Username);

            return RedirectToAction("Index", "Home");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            _logger.LogInformation("User logging out: {Username}", User?.Identity?.Name);

            // Eliminar cookie y sesión
            Response.Cookies.Delete("JWToken");
            HttpContext.Session.Remove("token");
            HttpContext.Session.Remove("JWToken");
            HttpContext.Session.Remove("user_id");
            HttpContext.Session.Clear();

            // Sign out cookie authentication
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);

            // Agregar mensaje para mostrar en la página de login
            TempData["LogoutMessage"] = "Sesión cerrada exitosamente. Por favor, inicie sesión nuevamente para actualizar sus permisos.";

            return RedirectToAction("Login", "Auth");
        }

        // Método de debug para verificar la información del usuario
        [HttpGet]
        public IActionResult DebugUserInfo()
        {
            var username = User?.Identity?.Name;
            var claims = User?.Claims?.ToList();
            var sessionToken = HttpContext.Session.GetString("token");
            var sessionJWToken = HttpContext.Session.GetString("JWToken");
            var sessionUserId = HttpContext.Session.GetString("user_id");

            _logger.LogInformation("DebugUserInfo - Username: {Username}, SessionUserId: {SessionUserId}", 
                username, sessionUserId ?? "NULL");

            var model = new
            {
                Username = username,
                Claims = claims,
                SessionToken = sessionToken,
                SessionJWToken = sessionJWToken,
                SessionUserId = sessionUserId
            };

            return View(model);
        }
    }
}
