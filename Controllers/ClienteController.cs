using gimnasio.Models;
using gimnasio.Services;
using Microsoft.AspNetCore.Mvc;
using MySqlConnector;
using Microsoft.AspNetCore.Authorization;

namespace gimnasio.Controllers;

[Authorize(Roles = "Administrador")]
public class ClienteController : Controller
{
    private readonly ClienteRepositorio _repo;

    public ClienteController(ClienteRepositorio repo)
    {
        _repo = repo;
    }

    // MOSTRAR Y BUSCAR CLIENTES
    // Permitido para todos los niveles
    public IActionResult Index(string? buscar)
    {
        var lista = string.IsNullOrWhiteSpace(buscar)
            ? _repo.ObtenerTodos()
            : _repo.Buscar(buscar);

        ViewBag.Buscar = buscar;
        return View(lista);
    }

    // VER DETALLES DEL CLIENTE
    // Permitido para todos los niveles
    public IActionResult Details(int id)
    {
        var cliente = _repo.ObtenerPorId(id);

        if (cliente == null)
            return NotFound();

        return View(cliente);
    }

    // MOSTRAR FORMULARIO DE REGISTRO
    // Permitido para todos los niveles
    public IActionResult Create()
    {
        return View(new Cliente());
    }

    // GUARDAR NUEVO CLIENTE
    // Permitido para todos los niveles
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Create(Cliente cliente)
    {
        cliente.Ci = cliente.Ci?.Trim() ?? "";
        cliente.Email = cliente.Email?.Trim() ?? "";

        if (_repo.ExisteCi(cliente.Ci))
        {
            ModelState.AddModelError(
                nameof(Cliente.Ci),
                "Ya existe un cliente con ese CI.");
        }

        if (!ModelState.IsValid)
            return View(cliente);

        _repo.Agregar(cliente);

        TempData["Exito"] =
            $"Cliente {cliente.NombreCompleto} registrado correctamente.";

        return RedirectToAction(nameof(Index));
    }

    // MOSTRAR FORMULARIO DE EDICIÓN
    // Solo nivel Medio y Completo
    [Authorize(Roles = "Medio,Completo")]
    public IActionResult Edit(int id)
    {
        var cliente = _repo.ObtenerPorId(id);

        if (cliente == null)
            return NotFound();

        return View(cliente);
    }

    // GUARDAR MODIFICACIONES DEL CLIENTE
    // Solo nivel Medio y Completo
    [Authorize(Roles = "Medio,Completo")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Edit(int id, Cliente cliente)
    {
        if (id != cliente.Id)
            return NotFound();

        cliente.Ci = cliente.Ci?.Trim() ?? "";
        cliente.Email = cliente.Email?.Trim() ?? "";

        if (_repo.ExisteCi(cliente.Ci, cliente.Id))
        {
            ModelState.AddModelError(
                nameof(Cliente.Ci),
                "Otro cliente ya tiene ese CI.");
        }

        if (!ModelState.IsValid)
            return View(cliente);

        if (!_repo.Actualizar(cliente))
            return NotFound();

        TempData["Exito"] =
            $"Los datos de {cliente.NombreCompleto} se actualizaron correctamente.";

        return RedirectToAction(nameof(Index));
    }

    // MOSTRAR CONFIRMACIÓN DE ELIMINACIÓN
    // Permitido para todos los niveles
    public IActionResult Delete(int id)
    {
        var cliente = _repo.ObtenerPorId(id);

        if (cliente == null)
            return NotFound();

        return View(cliente);
    }

    // ELIMINAR CLIENTE
    // Permitido para todos los niveles
    [HttpPost]
    [ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public IActionResult DeleteConfirmed(int id)
    {
        var cliente = _repo.ObtenerPorId(id);

        if (cliente == null)
            return NotFound();

        try
        {
            _repo.Eliminar(id);
        }
        catch (MySqlException ex) when (ex.Number == 1451)
        {
            TempData["Error"] =
                "No se puede eliminar este cliente porque "
                + "tiene membresías registradas. "
                + "Solicita a un administrador autorizado "
                + "que lo marque como inactivo.";

            return RedirectToAction(nameof(Index));
        }

        TempData["Exito"] =
            $"Cliente {cliente.NombreCompleto} eliminado correctamente.";

        return RedirectToAction(nameof(Index));
    }
}
