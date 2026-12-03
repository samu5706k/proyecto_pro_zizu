using System.Security.Claims;
using gimnasio.Models;
using gimnasio.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;

namespace gimnasio.Controllers;

[Authorize(Roles = "Completo")]
public class AdministradoresController : Controller
{
    private readonly AdministradorRepositorio _repo;

    public AdministradoresController(AdministradorRepositorio repo)
    {
        _repo = repo;
    }

    // COMPROBAR SI ES LA CUENTA ACTUAL
    private bool EsMiCuenta(int id)
    {
        return int.TryParse(
            User.FindFirstValue(ClaimTypes.NameIdentifier),
            out var actual) && actual == id;
    }

    // VALIDAR NIVEL DE ACCESO
    private void ValidarNivel(Administrador administrador)
    {
        if (administrador.NivelAcceso is not
            ("Limitado" or "Medio" or "Completo"))
        {
            ModelState.AddModelError(
                nameof(Administrador.NivelAcceso),
                "Selecciona un nivel de acceso válido.");
        }
    }

    // LISTAR ADMINISTRADORES
    public IActionResult Index(string? buscar)
    {
        var lista = string.IsNullOrWhiteSpace(buscar)
            ? _repo.ObtenerTodos()
            : _repo.Buscar(buscar);

        ViewBag.Buscar = buscar;

        return View(lista);
    }

    // FORMULARIO DE REGISTRO
    [HttpGet]
    public IActionResult Create()
    {
        return View(new Administrador());
    }

    // REGISTRAR ADMINISTRADOR CON CONTRASEÑA
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Create(
        Administrador administrador,
        string? password,
        string? confirmarPassword)
    {
        administrador.Ci =
            administrador.Ci?.Trim() ?? string.Empty;

        administrador.Email =
            administrador.Email?.Trim() ?? string.Empty;

        ValidarNivel(administrador);

        if (_repo.ExisteCi(administrador.Ci))
        {
            ModelState.AddModelError(
                nameof(Administrador.Ci),
                "Ya existe un administrador con ese CI.");
        }

        if (_repo.ExisteEmail(administrador.Email))
        {
            ModelState.AddModelError(
                nameof(Administrador.Email),
                "Ya existe un administrador con ese correo.");
        }

        if (string.IsNullOrEmpty(password) ||
            password.Length < 12)
        {
            ModelState.AddModelError(
                "password",
                "La contraseña debe tener al menos 12 caracteres.");
        }

        if (password != confirmarPassword)
        {
            ModelState.AddModelError(
                "confirmarPassword",
                "Las contraseñas no coinciden.");
        }

        if (!ModelState.IsValid)
            return View(administrador);

        var hasher = new PasswordHasher<Administrador>();

        string hash = hasher.HashPassword(
            administrador,
            password!);

        _repo.AgregarConCredenciales(administrador, hash);

        TempData["Exito"] =
            "Administrador registrado correctamente.";

        return RedirectToAction(nameof(Index));
    }

    // FORMULARIO DE EDICION
    [HttpGet]
    public IActionResult Edit(int id)
    {
        var administrador = _repo.ObtenerPorId(id);

        if (administrador is null)
            return NotFound();

        return View(administrador);
    }

    // GUARDAR MODIFICACIONES
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Edit(
        int id, Administrador administrador)
    {
        if (id != administrador.Id)
            return NotFound();

        var anterior = _repo.ObtenerPorId(id);

        if (anterior is null)
            return NotFound();

        ValidarNivel(administrador);

        // PROTEGER LA PROPIA CUENTA
        if (EsMiCuenta(id))
        {
            if (administrador.NivelAcceso != "Completo")
            {
                ModelState.AddModelError(
                    nameof(Administrador.NivelAcceso),
                    "No puedes reducir el nivel de tu propia cuenta.");
            }

            if (!administrador.Activo)
            {
                ModelState.AddModelError(
                    nameof(Administrador.Activo),
                    "No puedes desactivar tu propia cuenta.");
            }
        }

        administrador.Ci =
            administrador.Ci?.Trim() ?? string.Empty;

        administrador.Email =
            administrador.Email?.Trim() ?? string.Empty;

        if (_repo.ExisteCi(administrador.Ci, administrador.Id))
        {
            ModelState.AddModelError(
                nameof(Administrador.Ci),
                "Ya existe otro administrador con ese CI.");
        }

        if (!string.Equals(
                anterior.Email,
                administrador.Email,
                StringComparison.OrdinalIgnoreCase)
            && _repo.ExisteEmail(administrador.Email))
        {
            ModelState.AddModelError(
                nameof(Administrador.Email),
                "Ya existe otro administrador con ese correo.");
        }

        if (!ModelState.IsValid)
            return View(administrador);

        if (!_repo.Actualizar(administrador))
            return NotFound();

        TempData["Exito"] =
            "Administrador actualizado correctamente.";

        return RedirectToAction(nameof(Index));
    }

    // CONFIRMAR ELIMINACION
    [HttpGet]
    public IActionResult Delete(int id)
    {
        if (EsMiCuenta(id))
        {
            TempData["Error"] =
                "No puedes eliminar tu propia cuenta.";

            return RedirectToAction(nameof(Index));
        }

        var administrador = _repo.ObtenerPorId(id);

        if (administrador is null)
            return NotFound();

        return View(administrador);
    }

    // ELIMINAR ADMINISTRADOR
    [HttpPost]
    [ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public IActionResult DeleteConfirmed(int id)
    {
        if (EsMiCuenta(id))
        {
            TempData["Error"] =
                "No puedes eliminar tu propia cuenta.";

            return RedirectToAction(nameof(Index));
        }

        var administrador = _repo.ObtenerPorId(id);

        if (administrador is null)
            return NotFound();

        if (!_repo.Eliminar(id))
            return NotFound();

        TempData["Exito"] =
            "Administrador eliminado correctamente.";

        return RedirectToAction(nameof(Index));
    }

    // CONTROL DE ACCESOS
    public IActionResult Accesos()
    {
        return View(_repo.ObtenerTodos());
    }

    // ACTIVAR O DESACTIVAR CUENTAS
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult CambiarEstado(int id)
    {
        if (EsMiCuenta(id))
        {
            TempData["Error"] =
                "No puedes desactivar tu propia cuenta.";

            return RedirectToAction(nameof(Accesos));
        }

        var administrador = _repo.ObtenerPorId(id);

        if (administrador is null)
            return NotFound();

        administrador.Activo = !administrador.Activo;

        _repo.Actualizar(administrador);

        TempData["Exito"] =
            "Estado de acceso actualizado correctamente.";

        return RedirectToAction(nameof(Accesos));
    }
}
