using gimnasio.Models;
using gimnasio.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MySqlConnector;

namespace gimnasio.Controllers;

[Authorize(Roles = "Administrador")]
public class PagosController : Controller
{
    private readonly PagoRepositorio _repo;
    private readonly MembresiaRepositorio _membresias;

    public PagosController(
        PagoRepositorio repo,
        MembresiaRepositorio membresias)
    {
        _repo = repo;
        _membresias = membresias;
    }

    private void CargarMembresias()
    {
        ViewBag.Membresias = _membresias.ObtenerTodos();
    }

    public IActionResult Index(
        string? buscar, int? membresiaId)
    {
        var lista = _repo.ObtenerTodos(buscar, membresiaId);

        ViewBag.Buscar = buscar;
        ViewBag.MembresiaId = membresiaId;

        return View(lista);
    }

    public IActionResult Details(int id)
    {
        var pago = _repo.ObtenerPorId(id);

        if (pago == null)
            return NotFound();

        return View(pago);
    }

    // REGISTRAR PAGOS: TODOS
    [HttpGet]
    public IActionResult Create(int? membresiaId)
    {
        CargarMembresias();

        return View(new Pago
        {
            MembresiaId = membresiaId ?? 0
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Create(Pago modelo)
    {
        ValidarMonto(modelo);

        if (!ModelState.IsValid)
        {
            CargarMembresias();
            return View(modelo);
        }

        try
        {
            _repo.Agregar(modelo);
        }
        catch (MySqlException ex) when (ex.SqlState == "45000")
        {
            // Error de validación lanzado por sp_registrar_pago
            ModelState.AddModelError(nameof(Pago.Monto), ex.Message);

            CargarMembresias();
            return View(modelo);
        }

        TempData["Exito"] =
            "Pago registrado correctamente.";

        return RedirectToAction(nameof(Index));
    }

    // EDITAR PAGOS: MEDIO Y COMPLETO
    [Authorize(Roles = "Medio,Completo")]
    [HttpGet]
    public IActionResult Edit(int id)
    {
        var pago = _repo.ObtenerPorId(id);

        if (pago == null)
            return NotFound();

        CargarMembresias();
        return View(pago);
    }

    [Authorize(Roles = "Medio,Completo")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Edit(int id, Pago modelo)
    {
        if (id != modelo.Id)
            return NotFound();

        if (_repo.ObtenerPorId(id) == null)
            return NotFound();

        ValidarMonto(modelo, id);

        if (!ModelState.IsValid)
        {
            CargarMembresias();
            return View(modelo);
        }

        _repo.Actualizar(modelo);

        TempData["Exito"] =
            "Pago actualizado correctamente.";

        return RedirectToAction(nameof(Index));
    }

    // ELIMINAR PAGOS: SOLO COMPLETO
    [Authorize(Roles = "Completo")]
    [HttpGet]
    public IActionResult Delete(int id)
    {
        var pago = _repo.ObtenerPorId(id);

        if (pago == null)
            return NotFound();

        return View(pago);
    }

    [Authorize(Roles = "Completo")]
    [HttpPost]
    [ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public IActionResult DeleteConfirmed(int id)
    {
        if (!_repo.Eliminar(id))
            return NotFound();

        TempData["Exito"] =
            "Pago eliminado correctamente.";

        return RedirectToAction(nameof(Index));
    }

    private void ValidarMonto(Pago pago, int? pagoActualId = null)
    {
        var membresia = _membresias.ObtenerPorId(
            pago.MembresiaId);

        if (membresia == null)
        {
            ModelState.AddModelError(
                nameof(Pago.MembresiaId),
                "Selecciona una membresía existente.");

            return;
        }

        decimal disponible =
            membresia.Precio - membresia.TotalPagado;

        if (pagoActualId.HasValue)
        {
            var anterior = _repo.ObtenerPorId(
                pagoActualId.Value);

            if (anterior != null &&
                anterior.MembresiaId == pago.MembresiaId)
            {
                disponible += anterior.Monto;
            }
        }

        if (pago.Monto > Math.Max(0m, disponible))
        {
            ModelState.AddModelError(
                nameof(Pago.Monto),
                $"El monto supera el saldo disponible "
                + $"de Bs {Math.Max(0m, disponible):N2}.");
        }
    }
}
