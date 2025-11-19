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

        public AuthController(IAuthService authService)
        {
            _authService = authService;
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

            var token = await _authService.LoginAsync(vm.Username, vm.Password);
            if (string.IsNullOrEmpty(token))
            {
                ModelState.AddModelError(string.Empty, "Usuario o contraseña inválidos");
                return View(vm);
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

            // Crear claims y principal para autenticación de la aplicación (cookie)
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.Name, vm.Username),
                new Claim("jwt", token)
            };

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);

            var authProperties = new AuthenticationProperties
            {
                IsPersistent = true,
                ExpiresUtc = DateTimeOffset.UtcNow.AddHours(8)
            };

            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal, authProperties);

            return RedirectToAction("Index", "Home");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            // Eliminar cookie y sesión
            Response.Cookies.Delete("JWToken");
            HttpContext.Session.Remove("token");
            HttpContext.Session.Remove("JWToken");
            HttpContext.Session.Clear();

            // Sign out cookie authentication
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);

            return RedirectToAction("Index", "Home");
        }
    }
}
