using Microsoft.AspNetCore.Authentication.Cookies;
using AppWebReservaciones;
using AppWebReservaciones.Services;
using AppWebReservaciones.Models;

var builder = WebApplication.CreateBuilder(args);

// MVC + sessions
builder.Services.AddControllersWithViews();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

// Authentication (cookie to store UI principal)
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Auth/Login";
        options.AccessDeniedPath = "/Auth/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
    });

// HttpClientFactory named clients
builder.Services.AddHttpClient("security", c =>
    c.BaseAddress = new Uri("http://APISecurityProy.somee.com"));

builder.Services.AddHttpClient("reservaciones", c =>
    c.BaseAddress = new Uri("http://ApiReservacionesProy.somee.com"));

// DI de servicios existentes
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<AppWebReservaciones.Services.IApiClientService, AppWebReservaciones.Services.ApiClientService>();
builder.Services.AddScoped<AppWebReservaciones.Services.IAuthService, AppWebReservaciones.Services.AuthService>();

// Registrar EmailSettings, EmailService y PdfService
builder.Services.Configure<EmailSettings>(builder.Configuration.GetSection("EmailSettings"));
builder.Services.AddScoped<IEmailService, EmailService>();
builder.Services.AddScoped<IPdfService, PdfService>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}
app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();
app.UseSession();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(name: "default", pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();