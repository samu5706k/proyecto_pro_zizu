using System.Security.Claims;
using gimnasio.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Controllers;

namespace gimnasio.Services;

public class AuditoriaFiltro : IAsyncActionFilter
{
    private readonly AuditoriaRepositorio _repo;
    private readonly ILogger<AuditoriaFiltro> _logger;

    public AuditoriaFiltro(
        AuditoriaRepositorio repo,
        ILogger<AuditoriaFiltro> logger)
    {
        _repo = repo;
        _logger = logger;
    }

    public async Task OnActionExecutionAsync(
        ActionExecutingContext context,
        ActionExecutionDelegate next)
    {
        var usuario = context.HttpContext.User;

        if (!HttpMethods.IsPost(context.HttpContext.Request.Method)
            || usuario.Identity?.IsAuthenticated != true
            || context.Controller is not Controller controlador
            || context.ActionDescriptor
                is not ControllerActionDescriptor descriptor)
        {
            await next();
            return;
        }

        string? modulo = descriptor.ControllerName switch
        {
            "Cliente" => "Clientes",
            "Entrenadores" => "Entrenadores",
            "Productos" => "Productos",
            "Membresias" => "Membresías",
            "Pagos" => "Pagos",
            "Administradores" => "Administradores",
            _ => null
        };

        string? accion = descriptor.ActionName switch
        {
            "Create" => "Registro",
            "Edit" => "Modificación",
            "Delete" => "Eliminación",
            "DeleteConfirmed" => "Eliminación",
            "CambiarEstado" => "Cambio de estado",
            _ => null
        };

        if (modulo == null || accion == null)
        {
            await next();
            return;
        }

        string? idTexto = usuario.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (!int.TryParse(idTexto, out int adminId))
        {
            await next();
            return;
        }

        string nivel = usuario.IsInRole("Completo")
            ? "Completo"
            : usuario.IsInRole("Medio")
                ? "Medio"
                : "Limitado";

        var argumentos = context.ActionArguments.Values.ToArray();

        // Eliminar un posible mensaje anterior de éxito
        controlador.TempData.Remove("Exito");

        // EJECUTAR LA OPERACION ORIGINAL
        var resultado = await next();

        if (resultado.Canceled ||
            resultado.Exception != null ||
            resultado.Result is not RedirectToActionResult ||
            controlador.TempData.Peek("Exito") is not string)
        {
            return;
        }

        int? registroId = argumentos
            .Select(ObtenerId)
            .FirstOrDefault(x => x.HasValue);

        string detalle =
            $"{accion} en el módulo {modulo}.";

        // GUARDAR EL NIVEL Y ESTADO RESULTANTE
        // CUANDO SE REGISTRA O EDITA UN ADMINISTRADOR

        var administrador = argumentos
            .OfType<Administrador>()
            .FirstOrDefault();

        if (administrador != null)
        {
            detalle +=
                $" Nivel: {administrador.NivelAcceso}." +
                $" Estado: {(administrador.Activo ? "Activo" : "Inactivo")}.";
        }

        try
        {
            _repo.Registrar(new AuditoriaRegistro
            {
                AdministradorId = adminId,

                AdministradorNombre =
                    usuario.Identity?.Name ?? "Administrador",

                NivelAcceso = nivel,

                Modulo = modulo,

                Accion = accion,

                RegistroId = registroId,

                Detalle = detalle
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "No se pudo registrar la actividad de auditoría.");

            controlador.TempData["AuditoriaError"] =
                "La operación se realizó, pero no pudo guardarse " +
                "en el historial de auditoría.";
        }
    }

    private static int? ObtenerId(object? modelo)
    {
        int id = modelo switch
        {
            Cliente c => c.Id,
            Entrenador e => e.Id,
            Producto p => p.Id,
            Membresia m => m.Id,
            Pago p => p.Id,
            Administrador a => a.Id,
            int numero => numero,
            _ => 0
        };

        return id > 0 ? id : null;
    }
}