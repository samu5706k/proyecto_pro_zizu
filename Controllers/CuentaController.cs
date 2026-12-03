using System.Security.Claims;
using gimnasio.Models;
using gimnasio.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace gimnasio.Controllers;

[Authorize(Roles = "Administrador")]
public class CuentaController : Controller
{
    private readonly LoginRepositorio _repo;

    public CuentaController(LoginRepositorio repo)
    {
        _repo = repo;
    }

    // MOSTRAR FORMULARIO

    [HttpGet]
    public IActionResult CambiarPassword()
    {
        return View(new CambiarPasswordViewModel());
    }

    // GUARDAR NUEVA CONTRASEÑA

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CambiarPassword(
        CambiarPasswordViewModel modelo)
    {
        if (!ModelState.IsValid)
            return View(modelo);

        if (modelo.PasswordActual == modelo.PasswordNueva)
        {
            ModelState.AddModelError(
                nameof(modelo.PasswordNueva),
                "La nueva contraseña debe ser diferente a la actual.");

            return View(modelo);
        }

        string? idTexto = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        string? versionTexto = User.FindFirstValue(
            "VersionSesion");

        if (!int.TryParse(idTexto, out int id) ||
            !int.TryParse(versionTexto, out int version))
        {
            return Forbid();
        }

        bool cambiado = _repo.CambiarPassword(
            id,
            version,
            modelo.PasswordActual,
            modelo.PasswordNueva);

        if (!cambiado)
        {
            ModelState.AddModelError(
                nameof(modelo.PasswordActual),
                "La contraseña actual no es correcta o la sesión cambió.");

            return View(modelo);
        }

        // CERRAR SESION POR SEGURIDAD

        await HttpContext.SignOutAsync(
            CookieAuthenticationDefaults.AuthenticationScheme);

        TempData["ClaveCambiada"] =
            "Contraseña actualizada correctamente. " +
            "Inicia sesión con tu nueva contraseña.";

        return RedirectToAction("Index", "Login");
    }
}