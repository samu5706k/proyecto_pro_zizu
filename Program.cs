using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using gimnasio.Services;

var builder = WebApplication.CreateBuilder(args);

// CONFIGURAR MVC Y AUDITORIA AUTOMATICA

builder.Services.AddControllersWithViews(options =>
{
    options.Filters.AddService<AuditoriaFiltro>();
});

// REPOSITORIOS

builder.Services.AddScoped<EntrenadorRepositorio>();
builder.Services.AddScoped<ClienteRepositorio>();
builder.Services.AddScoped<AdministradorRepositorio>();
builder.Services.AddScoped<LoginRepositorio>();
builder.Services.AddScoped<ProductoRepositorio>();
builder.Services.AddScoped<MembresiaRepositorio>();
builder.Services.AddScoped<PagoRepositorio>();
builder.Services.AddScoped<AuditoriaRepositorio>();

// FILTRO DE AUDITORIA

builder.Services.AddScoped<AuditoriaFiltro>();

// AUTENTICACION

builder.Services
    .AddAuthentication(
        CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Login";

        options.AccessDeniedPath =
            "/Login/AccesoDenegado";

        options.Cookie.HttpOnly = true;

        options.Cookie.SameSite = SameSiteMode.Lax;

        options.Cookie.SecurePolicy =
            CookieSecurePolicy.SameAsRequest;

        options.ExpireTimeSpan =
            TimeSpan.FromMinutes(30);

        options.SlidingExpiration = true;

        // VALIDAR SESION, NIVEL Y CONTRASEÑA

        options.Events.OnValidatePrincipal = async context =>
        {
            var principal = context.Principal;

            string? idTexto =
                principal?.FindFirstValue(
                    ClaimTypes.NameIdentifier);

            string? versionTexto =
                principal?.FindFirstValue("VersionSesion");

            var roles = principal?
                .FindAll(ClaimTypes.Role)
                .Select(c => c.Value)
                .ToArray()
                ?? Array.Empty<string>();

            string? nivel = roles.FirstOrDefault(r =>
                r is "Limitado" or "Medio" or "Completo");

            var repo = context.HttpContext.RequestServices
                .GetRequiredService<LoginRepositorio>();

            bool sesionValida =
                int.TryParse(idTexto, out int id)
                && int.TryParse(versionTexto, out int version)
                && roles.Length == 2
                && roles.Contains("Administrador")
                && nivel != null
                && repo.SesionVigente(id, nivel, version);

            if (!sesionValida)
            {
                context.RejectPrincipal();

                await context.HttpContext.SignOutAsync(
                    CookieAuthenticationDefaults
                        .AuthenticationScheme);
            }
        };
    });

builder.Services.AddAuthorization();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");

    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseRouting();

// SEGURIDAD

app.UseAuthentication();

app.UseAuthorization();

// ARCHIVOS ESTATICOS

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Login}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();