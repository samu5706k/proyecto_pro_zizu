using gimnasio.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace gimnasio.Controllers;

[Authorize(Roles = "Completo")]
public class AuditoriaController : Controller
{
    private readonly AuditoriaRepositorio _repo;

    public AuditoriaController(AuditoriaRepositorio repo)
    {
        _repo = repo;
    }

    [HttpGet]
    public IActionResult Index(
        string? buscar, int pagina = 1)
    {
        pagina = Math.Clamp(pagina, 1, 100000);

        var lista = _repo.Buscar(buscar, pagina);

        ViewBag.Buscar = buscar;

        ViewBag.Pagina = pagina;

        ViewBag.TieneSiguiente = lista.Count > 50;

        return View(lista.Take(50).ToList());
    }
}