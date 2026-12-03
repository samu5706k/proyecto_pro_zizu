using System.Globalization;
using gimnasio.Models;
using gimnasio.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MySqlConnector;

namespace gimnasio.Controllers;

[Authorize(Roles = "Administrador")]
public class EstadisticasController : Controller
{
    private readonly ClienteRepositorio _clientes;
    private readonly EntrenadorRepositorio _entrenadores;
    private readonly AdministradorRepositorio _administradores;
    private readonly MembresiaRepositorio _membresias;
    private readonly PagoRepositorio _pagos;
    private readonly ProductoRepositorio _productos;
    private readonly string _conexion;

    private static readonly CultureInfo Cultura =
        CultureInfo.GetCultureInfo("es-BO");

    public EstadisticasController(
        ClienteRepositorio clientes,
        EntrenadorRepositorio entrenadores,
        AdministradorRepositorio administradores,
        MembresiaRepositorio membresias,
        PagoRepositorio pagos,
        ProductoRepositorio productos,
        IConfiguration configuration)
    {
        _clientes = clientes;
        _entrenadores = entrenadores;
        _administradores = administradores;
        _membresias = membresias;
        _pagos = pagos;
        _productos = productos;

        _conexion = configuration.GetConnectionString("Gimnasio")
            ?? throw new InvalidOperationException(
                "Falta la conexión Gimnasio.");
    }

    [HttpGet]
    public IActionResult Index(
        string periodo = "mes",
        DateTime? desde = null,
        DateTime? hasta = null)
    {
        // FECHA ACTUAL EN BOLIVIA

        DateTime hoy = DateTime.UtcNow.AddHours(-4).Date;

        bool completo = User.IsInRole("Completo");

        bool economico =
            completo || User.IsInRole("Medio");

        // OBTENER DATOS ORIGINALES

        var clientes = _clientes.ObtenerTodos();
        var entrenadores = _entrenadores.ObtenerTodos();
        var membresias = _membresias.ObtenerTodos();
        var pagos = _pagos.ObtenerTodos();
        var productos = _productos.ObtenerTodos();

        // OBTENER DATOS GENERADOS POR TRIGGERS

        var historicoClientes = ObtenerHistoricoClientes();
        var historicoPagos = ObtenerHistoricoPagos();

        var modelo = new EstadisticasViewModel
        {
            Hoy = hoy
        };

        // CONFIGURAR FILTROS DE FECHA

        DateTime inicio =
            new DateTime(hoy.Year, hoy.Month, 1);

        DateTime fin = hoy;

        switch (periodo)
        {
            case "anio":
                inicio = new DateTime(hoy.Year, 1, 1);
                break;

            case "12meses":
                inicio = inicio.AddMonths(-11);
                break;

            case "todo":
                inicio = historicoClientes
                    .Select(x => x.Fecha)
                    .Concat(historicoPagos.Select(x => x.Fecha))
                    .Concat(membresias.Select(x => x.FechaInicio.Date))
                    .Where(x => x <= hoy)
                    .DefaultIfEmpty(inicio)
                    .Min();

                break;

            case "personalizado":
                inicio = desde?.Date ?? inicio;
                fin = hasta?.Date ?? hoy;

                if (inicio > fin ||
                    fin > hoy ||
                    inicio.Year < 1901 ||
                    (fin - inicio).TotalDays > 1827)
                {
                    modelo.Mensaje =
                        "Periodo inválido. Selecciona fechas válidas " +
                        "con una duración máxima de cinco años.";

                    inicio =
                        new DateTime(hoy.Year, hoy.Month, 1);

                    fin = hoy;

                    periodo = "mes";
                }

                break;

            default:
                periodo = "mes";
                break;
        }

        if (inicio.Year < 1901)
            inicio = new DateTime(1901, 1, 1);

        modelo.Periodo = periodo;
        modelo.Desde = inicio;
        modelo.Hasta = fin;

        // DATOS DENTRO DEL PERIODO

        var inscripcionesPeriodo = historicoClientes
            .Where(x => x.Fecha >= inicio &&
                        x.Fecha <= fin)
            .ToList();

        var resumenPagos = historicoPagos
            .Where(x => x.Fecha >= inicio &&
                        x.Fecha <= fin)
            .ToList();

        var pagosPeriodo = pagos
            .Where(x => x.FechaPago.Date >= inicio &&
                        x.FechaPago.Date <= fin)
            .ToList();

        long nuevosClientes = inscripcionesPeriodo
            .Sum(x => x.Cantidad);

        long cantidadPagos = resumenPagos
            .Sum(x => x.Cantidad);

        decimal ingresos = resumenPagos
            .Sum(x => x.Total);

        // ESTADO ACTUAL DE CLIENTES

        int clientesActivos =
            clientes.Count(x => x.Activo);

        int clientesInactivos =
            clientes.Count - clientesActivos;

        // ESTADO ACTUAL DE MEMBRESIAS

        var vigentes = membresias
            .Where(x => x.Activa &&
                        x.FechaInicio.Date <= hoy &&
                        x.FechaVencimiento.Date >= hoy)
            .ToList();

        int vencidas = membresias.Count(x =>
            x.Activa &&
            x.FechaVencimiento.Date < hoy);

        int pendientes = membresias.Count(x =>
            x.Activa &&
            x.FechaInicio.Date > hoy);

        int inactivas =
            membresias.Count(x => !x.Activa);

        decimal saldoPendiente = membresias
            .Where(x => x.Activa)
            .Sum(x => x.SaldoPendiente);

        // ESTADO ACTUAL DE PRODUCTOS

        int agotados =
            productos.Count(x => x.Activo &&
                                 x.Stock == 0);

        int stockBajo =
            productos.Count(x => x.Activo &&
                                 x.Stock > 0 &&
                                 x.Stock <= 5);

        decimal valorInventario = productos
            .Where(x => x.Activo)
            .Sum(x => x.Precio * x.Stock);

        // MESES DEL PERIODO

        var meses = ObtenerMeses(inicio, fin);

        string[] etiquetasMeses = meses
            .Select(x => x.ToString("MMM yyyy", Cultura))
            .ToArray();

        // COMPARACION CON EL AÑO ANTERIOR

        DateTime inicioAnterior = inicio.AddYears(-1);
        DateTime finAnterior = fin.AddYears(-1);

        var clientesMes = inscripcionesPeriodo
            .GroupBy(x => Mes(x.Fecha))
            .ToDictionary(
                g => g.Key,
                g => (decimal)g.Sum(x => x.Cantidad));

        var clientesAnterior = historicoClientes
            .Where(x => x.Fecha >= inicioAnterior &&
                        x.Fecha <= finAnterior)
            .GroupBy(x => Mes(x.Fecha))
            .ToDictionary(
                g => g.Key,
                g => (decimal)g.Sum(x => x.Cantidad));

        var ingresosMes = resumenPagos
            .GroupBy(x => Mes(x.Fecha))
            .ToDictionary(
                g => g.Key,
                g => g.Sum(x => x.Total));

        var ingresosAnterior = historicoPagos
            .Where(x => x.Fecha >= inicioAnterior &&
                        x.Fecha <= finAnterior)
            .GroupBy(x => Mes(x.Fecha))
            .ToDictionary(
                g => g.Key,
                g => g.Sum(x => x.Total));

        var graficaClientes = new EstadisticaGrafica(
            "Inscripciones por mes",
            "line",
            etiquetasMeses,
            new List<EstadisticaSerie>
            {
                new("Periodo seleccionado",
                    meses.Select(x =>
                        clientesMes.GetValueOrDefault(x)).ToArray()),

                new("Año anterior",
                    meses.Select(x =>
                        clientesAnterior.GetValueOrDefault(
                            x.AddYears(-1))).ToArray())
            },
            "",
            "Datos de la tabla estadisticas_clientes."
        );

        var graficaIngresos = new EstadisticaGrafica(
            "Comparación de ingresos mensuales",
            "bar",
            etiquetasMeses,
            new List<EstadisticaSerie>
            {
                new("Periodo seleccionado",
                    meses.Select(x =>
                        ingresosMes.GetValueOrDefault(x)).ToArray()),

                new("Año anterior",
                    meses.Select(x =>
                        ingresosAnterior.GetValueOrDefault(
                            x.AddYears(-1))).ToArray())
            },
            "Bs",
            "Datos actualizados por los triggers de pagos."
        );

        // ======================================
        // SECCION 1: RESUMEN GENERAL
        // ======================================

        var resumen = Seccion(
            "resumen",
            "Resumen",
            "bi-grid-1x2-fill",
            "Indicadores principales del gimnasio."
        );

        Tarjeta(resumen,
            "Clientes registrados",
            Numero(clientes.Count),
            "bi-people-fill",
            "azul",
            "Total actual");

        Tarjeta(resumen,
            "Clientes activos",
            Numero(clientesActivos),
            "bi-person-check-fill",
            "verde",
            Porcentaje(clientesActivos, clientes.Count));

        Tarjeta(resumen,
            "Nuevas inscripciones",
            Numero(nuevosClientes),
            "bi-person-plus-fill",
            "azul",
            "Periodo seleccionado");

        Tarjeta(resumen,
            "Membresías vigentes",
            Numero(vigentes.Count),
            "bi-calendar-check-fill",
            "morado",
            "Estado actual");

        Tarjeta(resumen,
            "Membresías vencidas",
            Numero(vencidas),
            "bi-calendar-x-fill",
            "rojo");

        Tarjeta(resumen,
            "Entrenadores",
            Numero(entrenadores.Count),
            "bi-person-workspace",
            "morado");

        Tarjeta(resumen,
            "Productos registrados",
            Numero(productos.Count),
            "bi-box-seam-fill",
            "naranja");

        Tarjeta(resumen,
            "Pagos registrados",
            Numero(cantidadPagos),
            "bi-receipt",
            "verde",
            "Periodo seleccionado");

        if (economico)
        {
            Tarjeta(resumen,
                "Ingresos del periodo",
                Dinero(ingresos),
                "bi-cash-stack",
                "verde");

            Tarjeta(resumen,
                "Saldo pendiente",
                Dinero(saldoPendiente),
                "bi-wallet2",
                "naranja",
                "Membresías activas");
        }

        resumen.Graficas.Add(graficaClientes);

        if (economico)
            resumen.Graficas.Add(graficaIngresos);

        resumen.Graficas.Add(Grafica(
            "Estado de los clientes",
            "doughnut",
            new[] { "Activos", "Inactivos" },
            new decimal[]
            {
                clientesActivos,
                clientesInactivos
            }
        ));

        resumen.Graficas.Add(Grafica(
            "Estado de las membresías",
            "doughnut",
            new[]
            {
                "Vigentes",
                "Vencidas",
                "Pendientes",
                "Inactivas"
            },
            new decimal[]
            {
                vigentes.Count,
                vencidas,
                pendientes,
                inactivas
            }
        ));

        modelo.Secciones.Add(resumen);

        // ======================================
        // SECCION 2: CLIENTES
        // ======================================

        var secClientes = Seccion(
            "clientes",
            "Clientes",
            "bi-people-fill",
            "Crecimiento, edades y estado de los socios."
        );

        Tarjeta(secClientes,
            "Total de clientes",
            Numero(clientes.Count),
            "bi-people",
            "azul");

        Tarjeta(secClientes,
            "Activos",
            Numero(clientesActivos),
            "bi-person-check",
            "verde",
            Porcentaje(clientesActivos, clientes.Count));

        Tarjeta(secClientes,
            "Inactivos",
            Numero(clientesInactivos),
            "bi-person-x",
            "rojo",
            Porcentaje(clientesInactivos, clientes.Count));

        Tarjeta(secClientes,
            "Nuevas inscripciones",
            Numero(nuevosClientes),
            "bi-person-plus",
            "morado",
            "Periodo seleccionado");

        secClientes.Graficas.Add(graficaClientes);

        secClientes.Graficas.Add(Grafica(
            "Clientes activos e inactivos",
            "doughnut",
            new[] { "Activos", "Inactivos" },
            new decimal[]
            {
                clientesActivos,
                clientesInactivos
            }
        ));

        // CALCULAR EDADES

        var edades = clientes
            .Where(x =>
                x.FechaNacimiento.HasValue &&
                x.FechaNacimiento.Value.Date <= hoy)
            .Select(x =>
                CalcularEdad(x.FechaNacimiento!.Value, hoy))
            .ToList();

        string[] gruposEdad =
        {
            "Menores de 18",
            "18 - 24",
            "25 - 34",
            "35 - 44",
            "45 - 54",
            "55 - 64",
            "65 o más"
        };

        decimal[] cantidadesEdad =
        {
            edades.Count(x => x < 18),
            edades.Count(x => x >= 18 && x <= 24),
            edades.Count(x => x >= 25 && x <= 34),
            edades.Count(x => x >= 35 && x <= 44),
            edades.Count(x => x >= 45 && x <= 54),
            edades.Count(x => x >= 55 && x <= 64),
            edades.Count(x => x >= 65)
        };

        secClientes.Graficas.Add(Grafica(
            "Distribución de edades",
            "bar",
            gruposEdad,
            cantidadesEdad,
            "",
            $"Clientes sin fecha válida: " +
            $"{clientes.Count - edades.Count}."
        ));

        modelo.Secciones.Add(secClientes);

        // ======================================
        // SECCION 3: MEMBRESIAS
        // ======================================

        var secMembresias = Seccion(
            "membresias",
            "Membresías",
            "bi-calendar-check-fill",
            "Planes, vencimientos y seguimiento de socios."
        );

        Tarjeta(secMembresias,
            "Total",
            Numero(membresias.Count),
            "bi-calendar",
            "azul");

        Tarjeta(secMembresias,
            "Vigentes",
            Numero(vigentes.Count),
            "bi-calendar-check",
            "verde");

        Tarjeta(secMembresias,
            "Vencidas",
            Numero(vencidas),
            "bi-calendar-x",
            "rojo");

        Tarjeta(secMembresias,
            "Pendientes de iniciar",
            Numero(pendientes),
            "bi-hourglass",
            "naranja");

        Tarjeta(secMembresias,
            "Inactivas",
            Numero(inactivas),
            "bi-slash-circle",
            "rojo");

        foreach (int dias in new[] { 3, 7, 15, 30 })
        {
            int porVencer = vigentes.Count(x =>
                x.FechaVencimiento.Date <= hoy.AddDays(dias));

            Tarjeta(secMembresias,
                $"Vencen hasta en {dias} días",
                Numero(porVencer),
                "bi-alarm",
                "naranja",
                "Incluye vencimientos de hoy");
        }

        var planes = membresias
            .GroupBy(x => x.Plan)
            .OrderByDescending(g => g.Count())
            .ToList();

        Tarjeta(secMembresias,
            "Plan más registrado",
            planes.FirstOrDefault()?.Key ?? "Sin datos",
            "bi-trophy",
            "morado");

        Tarjeta(secMembresias,
            "Plan menos registrado",
            planes.LastOrDefault()?.Key ?? "Sin datos",
            "bi-calendar-event",
            "azul");

        if (economico)
        {
            Tarjeta(secMembresias,
                "Saldo pendiente",
                Dinero(saldoPendiente),
                "bi-cash-coin",
                "naranja");
        }

        secMembresias.Graficas.Add(Grafica(
            "Membresías por tipo de plan",
            "pie",
            planes.Select(x => x.Key).ToArray(),
            planes.Select(x => (decimal)x.Count()).ToArray()
        ));

        secMembresias.Graficas.Add(Grafica(
            "Estado de las membresías",
            "doughnut",
            new[]
            {
                "Vigentes",
                "Vencidas",
                "Pendientes",
                "Inactivas"
            },
            new decimal[]
            {
                vigentes.Count,
                vencidas,
                pendientes,
                inactivas
            }
        ));

        var vencimientos = vigentes
            .GroupBy(x =>
            {
                int dias =
                    (x.FechaVencimiento.Date - hoy).Days;

                if (dias <= 3) return "0 - 3 días";
                if (dias <= 7) return "4 - 7 días";
                if (dias <= 15) return "8 - 15 días";
                if (dias <= 30) return "16 - 30 días";

                return "Más de 30 días";
            })
            .ToDictionary(x => x.Key, x => x.Count());

        string[] rangosVencimiento =
        {
            "0 - 3 días",
            "4 - 7 días",
            "8 - 15 días",
            "16 - 30 días",
            "Más de 30 días"
        };

        secMembresias.Graficas.Add(Grafica(
            "Próximos vencimientos",
            "bar",
            rangosVencimiento,
            rangosVencimiento.Select(x =>
                (decimal)vencimientos.GetValueOrDefault(x))
                .ToArray()
        ));

        var iniciosMembresias = membresias
            .Where(x => x.FechaInicio.Date >= inicio &&
                        x.FechaInicio.Date <= fin)
            .GroupBy(x => Mes(x.FechaInicio))
            .ToDictionary(
                x => x.Key,
                x => x.Count());

        secMembresias.Graficas.Add(Grafica(
            "Membresías iniciadas por mes",
            "line",
            etiquetasMeses,
            meses.Select(x =>
                (decimal)iniciosMembresias.GetValueOrDefault(x))
                .ToArray()
        ));

        modelo.Secciones.Add(secMembresias);

        // ======================================
        // SECCION 4: PAGOS
        // ======================================

        var secPagos = Seccion(
            "pagos",
            "Pagos",
            "bi-cash-stack",
            "Estadísticas de pagos y métodos de cobro."
        );

        Tarjeta(secPagos,
            "Cantidad de pagos",
            Numero(cantidadPagos),
            "bi-receipt",
            "azul",
            "Periodo seleccionado");

        var metodos = pagosPeriodo
            .GroupBy(x => x.Metodo)
            .OrderByDescending(x => x.Count())
            .ToList();

        Tarjeta(secPagos,
            "Método más utilizado",
            metodos.FirstOrDefault()?.Key ?? "Sin datos",
            "bi-credit-card",
            "morado");

        secPagos.Graficas.Add(Grafica(
            "Métodos de pago",
            "pie",
            metodos.Select(x => x.Key).ToArray(),
            metodos.Select(x => (decimal)x.Count()).ToArray(),
            "",
            "Cantidad y porcentaje de pagos por método."
        ));

        var cantidadPagosMes = resumenPagos
            .GroupBy(x => Mes(x.Fecha))
            .ToDictionary(
                x => x.Key,
                x => (decimal)x.Sum(y => y.Cantidad));

        secPagos.Graficas.Add(Grafica(
            "Cantidad de pagos por mes",
            "bar",
            etiquetasMeses,
            meses.Select(x =>
                cantidadPagosMes.GetValueOrDefault(x))
                .ToArray()
        ));

        // ESTADISTICAS ECONOMICAS:
        // SOLO MEDIO Y COMPLETO

        if (economico)
        {
            Tarjeta(secPagos,
                "Total recaudado",
                Dinero(ingresos),
                "bi-cash-stack",
                "verde");

            Tarjeta(secPagos,
                "Pago promedio",
                cantidadPagos > 0
                    ? Dinero(ingresos / cantidadPagos)
                    : "Sin datos",
                "bi-calculator",
                "azul");

            Tarjeta(secPagos,
                "Pago máximo",
                pagosPeriodo.Count > 0
                    ? Dinero(pagosPeriodo.Max(x => x.Monto))
                    : "Sin datos",
                "bi-arrow-up-circle",
                "verde");

            Tarjeta(secPagos,
                "Pago mínimo",
                pagosPeriodo.Count > 0
                    ? Dinero(pagosPeriodo.Min(x => x.Monto))
                    : "Sin datos",
                "bi-arrow-down-circle",
                "naranja");

            Tarjeta(secPagos,
                "Saldo pendiente",
                Dinero(saldoPendiente),
                "bi-wallet",
                "rojo");

            secPagos.Graficas.Add(graficaIngresos);

            var pagosPlan = pagosPeriodo
                .GroupBy(x => x.Plan)
                .OrderByDescending(x => x.Sum(y => y.Monto))
                .ToList();

            secPagos.Graficas.Add(Grafica(
                "Ingresos por tipo de membresía",
                "bar-horizontal",
                pagosPlan.Select(x => x.Key).ToArray(),
                pagosPlan.Select(x =>
                    x.Sum(y => y.Monto)).ToArray(),
                "Bs"
            ));

            secPagos.Graficas.Add(Grafica(
                "Ingresos por método de pago",
                "bar",
                metodos.Select(x => x.Key).ToArray(),
                metodos.Select(x =>
                    x.Sum(y => y.Monto)).ToArray(),
                "Bs"
            ));

            // INGRESOS DIARIOS DE LOS ULTIMOS 31 DIAS
            // DENTRO DEL PERIODO SELECCIONADO

            DateTime inicioDiario =
                fin.AddDays(-30) > inicio
                    ? fin.AddDays(-30)
                    : inicio;

            int cantidadDias =
                (fin - inicioDiario).Days + 1;

            var diasGrafica = Enumerable
                .Range(0, cantidadDias)
                .Select(x => inicioDiario.AddDays(x))
                .ToList();

            var pagosDiarios = resumenPagos
                .ToDictionary(x => x.Fecha, x => x.Total);

            secPagos.Graficas.Add(Grafica(
                "Ingresos diarios",
                "line",
                diasGrafica.Select(x =>
                    x.ToString("dd/MM")).ToArray(),
                diasGrafica.Select(x =>
                    pagosDiarios.GetValueOrDefault(x))
                    .ToArray(),
                "Bs",
                "Últimos 31 días del periodo como máximo."
            ));
        }

        modelo.Secciones.Add(secPagos);

        // ======================================
        // SECCION 5: ENTRENADORES
        // ======================================

        var secEntrenadores = Seccion(
            "entrenadores",
            "Entrenadores",
            "bi-person-workspace",
            "Personal, especialidades y antigüedad."
        );

        int entrenadoresActivos =
            entrenadores.Count(x => x.Activo);

        int entrenadoresInactivos =
            entrenadores.Count - entrenadoresActivos;

        Tarjeta(secEntrenadores,
            "Total",
            Numero(entrenadores.Count),
            "bi-people",
            "azul");

        Tarjeta(secEntrenadores,
            "Activos",
            Numero(entrenadoresActivos),
            "bi-person-check",
            "verde");

        Tarjeta(secEntrenadores,
            "Inactivos",
            Numero(entrenadoresInactivos),
            "bi-person-x",
            "rojo");

        var especialidades = entrenadores
            .GroupBy(x => x.Especialidad)
            .OrderByDescending(x => x.Count())
            .ToList();

        Tarjeta(secEntrenadores,
            "Especialidades",
            Numero(especialidades.Count),
            "bi-award",
            "morado");

        Tarjeta(secEntrenadores,
            "Antigüedad promedio",
            entrenadores.Count > 0
                ? entrenadores.Average(x =>
                    x.AniosAntiguedad).ToString("N1", Cultura)
                    + " años"
                : "Sin datos",
            "bi-clock-history",
            "azul");

        secEntrenadores.Graficas.Add(Grafica(
            "Entrenadores por especialidad",
            "bar-horizontal",
            especialidades.Select(x => x.Key).ToArray(),
            especialidades.Select(x =>
                (decimal)x.Count()).ToArray()
        ));

        secEntrenadores.Graficas.Add(Grafica(
            "Estado de los entrenadores",
            "doughnut",
            new[] { "Activos", "Inactivos" },
            new decimal[]
            {
                entrenadoresActivos,
                entrenadoresInactivos
            }
        ));

        // SALARIOS: SOLO NIVEL COMPLETO

        if (completo)
        {
            var personalActivo = entrenadores
                .Where(x => x.Activo)
                .ToList();

            Tarjeta(secEntrenadores,
                "Planilla mensual",
                Dinero(personalActivo.Sum(x => x.Salario)),
                "bi-cash-stack",
                "verde",
                "Entrenadores activos");

            Tarjeta(secEntrenadores,
                "Salario promedio",
                personalActivo.Count > 0
                    ? Dinero(personalActivo.Average(x => x.Salario))
                    : "Sin datos",
                "bi-wallet",
                "morado");

            secEntrenadores.Graficas.Add(Grafica(
                "Salarios por entrenador activo",
                "bar",
                personalActivo.Select(x =>
                    x.NombreCompleto).ToArray(),
                personalActivo.Select(x =>
                    x.Salario).ToArray(),
                "Bs"
            ));
        }

        modelo.Secciones.Add(secEntrenadores);

        // ======================================
        // SECCION 6: PRODUCTOS
        // ======================================

        var secProductos = Seccion(
            "productos",
            "Productos",
            "bi-box-seam-fill",
            "Control estadístico del inventario actual."
        );

        var productosActivos = productos
            .Where(x => x.Activo)
            .ToList();

        Tarjeta(secProductos,
            "Total de productos",
            Numero(productos.Count),
            "bi-boxes",
            "azul");

        Tarjeta(secProductos,
            "Productos activos",
            Numero(productosActivos.Count),
            "bi-check-circle",
            "verde");

        Tarjeta(secProductos,
            "Unidades disponibles",
            Numero(productosActivos.Sum(x => (long)x.Stock)),
            "bi-box-seam",
            "morado");

        Tarjeta(secProductos,
            "Productos agotados",
            Numero(agotados),
            "bi-exclamation-octagon",
            "rojo");

        Tarjeta(secProductos,
            "Stock bajo",
            Numero(stockBajo),
            "bi-exclamation-triangle",
            "naranja",
            "Entre 1 y 5 unidades");

        if (economico)
        {
            Tarjeta(secProductos,
                "Valor del inventario",
                Dinero(valorInventario),
                "bi-cash-stack",
                "verde",
                "Calculado a precio de venta");

            Tarjeta(secProductos,
                "Precio promedio",
                productosActivos.Count > 0
                    ? Dinero(productosActivos.Average(x => x.Precio))
                    : "Sin datos",
                "bi-tag",
                "azul");
        }

        var categorias = productos
            .GroupBy(x => x.Categoria)
            .OrderByDescending(x => x.Count())
            .ToList();

        secProductos.Graficas.Add(Grafica(
            "Productos por categoría",
            "pie",
            categorias.Select(x => x.Key).ToArray(),
            categorias.Select(x =>
                (decimal)x.Count()).ToArray()
        ));

        var stockCategoria = productosActivos
            .GroupBy(x => x.Categoria)
            .OrderByDescending(x => x.Sum(y => (long)y.Stock))
            .ToList();

        secProductos.Graficas.Add(Grafica(
            "Stock por categoría",
            "bar",
            stockCategoria.Select(x => x.Key).ToArray(),
            stockCategoria.Select(x =>
                (decimal)x.Sum(y => (long)y.Stock)).ToArray()
        ));

        var productosGrafica = productosActivos
            .OrderByDescending(x => x.Stock)
            .Take(20)
            .ToList();

        secProductos.Graficas.Add(Grafica(
            "Stock disponible por producto",
            "bar-horizontal",
            productosGrafica.Select(x => x.Nombre).ToArray(),
            productosGrafica.Select(x =>
                (decimal)x.Stock).ToArray(),
            "",
            "Hasta 20 productos con mayor stock."
        ));

        secProductos.Graficas.Add(Grafica(
            "Estado del inventario activo",
            "doughnut",
            new[]
            {
                "Disponible",
                "Stock bajo",
                "Agotado"
            },
            new decimal[]
            {
                productosActivos.Count - stockBajo - agotados,
                stockBajo,
                agotados
            }
        ));

        modelo.Secciones.Add(secProductos);

        // ======================================
        // SECCION 7: DISTRIBUCION DE POISSON
        // ======================================

        var secPoisson = Seccion(
            "poisson",
            "Poisson",
            "bi-calculator-fill",
            "Probabilidad de nuevas inscripciones por día."
        );

        DateTime? primeraInscripcion = historicoClientes
            .Where(x => x.Fecha <= fin)
            .Select(x => (DateTime?)x.Fecha)
            .Min();

        if (primeraInscripcion.HasValue)
        {
            DateTime inicioObservacion =
                primeraInscripcion.Value > inicio
                    ? primeraInscripcion.Value
                    : inicio;

            int diasObservados =
                (fin - inicioObservacion).Days + 1;

            if (diasObservados > 0)
            {
                long eventos = historicoClientes
                    .Where(x =>
                        x.Fecha >= inicioObservacion &&
                        x.Fecha <= fin)
                    .Sum(x => x.Cantidad);

                modelo.DiasPoisson = diasObservados;

                modelo.InscripcionesPoisson = eventos;

                modelo.InicioPoisson = inicioObservacion;

                modelo.LambdaPoisson =
                    (double)eventos / diasObservados;
            }
        }

        Tarjeta(secPoisson,
            "Inscripciones observadas",
            Numero(modelo.InscripcionesPoisson),
            "bi-people",
            "azul");

        Tarjeta(secPoisson,
            "Días observados",
            Numero(modelo.DiasPoisson),
            "bi-calendar-range",
            "morado");

        Tarjeta(secPoisson,
            "Lambda histórico",
            modelo.LambdaPoisson?.ToString("N4", Cultura)
                ?? "Sin datos",
            "bi-calculator",
            "verde",
            "Inscripciones promedio por día");

        modelo.Secciones.Add(secPoisson);

        // ======================================
        // SECCION 8: ADMINISTRACION
        // SOLO ACCESO COMPLETO
        // ======================================

        if (completo)
        {
            var administradores =
                _administradores.ObtenerTodos();

            var secAdmin = Seccion(
                "administracion",
                "Administración",
                "bi-shield-lock-fill",
                "Estadísticas de cuentas y auditoría."
            );

            Tarjeta(secAdmin,
                "Administradores",
                Numero(administradores.Count),
                "bi-person-badge",
                "azul");

            Tarjeta(secAdmin,
                "Cuentas activas",
                Numero(administradores.Count(x => x.Activo)),
                "bi-person-check",
                "verde");

            Tarjeta(secAdmin,
                "Cuentas inactivas",
                Numero(administradores.Count(x => !x.Activo)),
                "bi-person-x",
                "rojo");

            string[] niveles =
            {
                "Limitado",
                "Medio",
                "Completo"
            };

            secAdmin.Graficas.Add(Grafica(
                "Administradores por nivel de acceso",
                "doughnut",
                niveles,
                niveles.Select(n =>
                    (decimal)administradores.Count(
                        x => x.NivelAcceso == n)).ToArray()
            ));

            var auditoria = ObtenerAuditoria(inicio, fin);

            Tarjeta(secAdmin,
                "Actividades registradas",
                Numero(auditoria.Sum(x => x.Cantidad)),
                "bi-clipboard-data",
                "morado",
                "Periodo seleccionado");

            secAdmin.Graficas.Add(Grafica(
                "Actividades de auditoría por módulo",
                "bar-horizontal",
                auditoria.Select(x => x.Modulo).ToArray(),
                auditoria.Select(x =>
                    (decimal)x.Cantidad).ToArray()
            ));

            modelo.Secciones.Add(secAdmin);
        }

        return View(modelo);
    }

    // ==========================================
    // CONSULTAS SQL: TABLAS ESTADISTICAS
    // ==========================================

    private List<ClienteDia> ObtenerHistoricoClientes()
    {
        using var cn = new MySqlConnection(_conexion);
        cn.Open();

        using var cmd = new MySqlCommand(@"
            SELECT FechaRegistro,
                   COUNT(*) AS Cantidad
            FROM estadisticas_clientes
            GROUP BY FechaRegistro
            ORDER BY FechaRegistro;", cn);

        using var reader = cmd.ExecuteReader();

        var lista = new List<ClienteDia>();

        while (reader.Read())
        {
            lista.Add(new ClienteDia(
                reader.GetDateTime("FechaRegistro").Date,
                reader.GetInt64("Cantidad")
            ));
        }

        return lista;
    }

    private List<PagoDia> ObtenerHistoricoPagos()
    {
        using var cn = new MySqlConnection(_conexion);
        cn.Open();

        using var cmd = new MySqlCommand(@"
            SELECT Fecha,
                   CantidadPagos,
                   TotalIngresos
            FROM estadisticas_pagos
            ORDER BY Fecha;", cn);

        using var reader = cmd.ExecuteReader();

        var lista = new List<PagoDia>();

        while (reader.Read())
        {
            lista.Add(new PagoDia(
                reader.GetDateTime("Fecha").Date,
                reader.GetInt64("CantidadPagos"),
                reader.GetDecimal("TotalIngresos")
            ));
        }

        return lista;
    }

    private List<AuditoriaModulo> ObtenerAuditoria(
        DateTime inicio,
        DateTime fin)
    {
        using var cn = new MySqlConnection(_conexion);
        cn.Open();

        using var cmd = new MySqlCommand(@"
            SELECT Modulo,
                   COUNT(*) AS Cantidad
            FROM auditoria
            WHERE FechaUtc >= @Desde
              AND FechaUtc < @Hasta
            GROUP BY Modulo
            ORDER BY Cantidad DESC;", cn);

        cmd.Parameters.AddWithValue(
            "@Desde", inicio.AddHours(4));

        cmd.Parameters.AddWithValue(
            "@Hasta", fin.AddDays(1).AddHours(4));

        using var reader = cmd.ExecuteReader();

        var lista = new List<AuditoriaModulo>();

        while (reader.Read())
        {
            lista.Add(new AuditoriaModulo(
                reader.GetString("Modulo"),
                reader.GetInt64("Cantidad")
            ));
        }

        return lista;
    }

    // ==========================================
    // FUNCIONES AUXILIARES
    // ==========================================

    private static EstadisticaSeccion Seccion(
        string id,
        string titulo,
        string icono,
        string descripcion)
    {
        return new EstadisticaSeccion
        {
            Id = id,
            Titulo = titulo,
            Icono = icono,
            Descripcion = descripcion
        };
    }

    private static void Tarjeta(
        EstadisticaSeccion seccion,
        string titulo,
        string valor,
        string icono,
        string color,
        string detalle = "")
    {
        seccion.Tarjetas.Add(new EstadisticaTarjeta(
            titulo, valor, icono, color, detalle));
    }

    private static EstadisticaGrafica Grafica(
        string titulo,
        string tipo,
        string[] etiquetas,
        decimal[] valores,
        string unidad = "",
        string descripcion = "")
    {
        return new EstadisticaGrafica(
            titulo,
            tipo,
            etiquetas,
            new List<EstadisticaSerie>
            {
                new(titulo, valores)
            },
            unidad,
            descripcion
        );
    }

    private static DateTime Mes(DateTime fecha)
    {
        return new DateTime(fecha.Year, fecha.Month, 1);
    }

    private static List<DateTime> ObtenerMeses(
        DateTime inicio,
        DateTime fin)
    {
        var lista = new List<DateTime>();

        DateTime actual = Mes(inicio);

        while (actual <= fin)
        {
            lista.Add(actual);
            actual = actual.AddMonths(1);
        }

        return lista;
    }

    private static int CalcularEdad(
        DateTime nacimiento,
        DateTime hoy)
    {
        int edad = hoy.Year - nacimiento.Year;

        if (nacimiento.Date > hoy.AddYears(-edad))
            edad--;

        return Math.Max(0, edad);
    }

    private static string Numero(long valor)
    {
        return valor.ToString("N0", Cultura);
    }

    private static string Dinero(decimal valor)
    {
        return "Bs " + valor.ToString("N2", Cultura);
    }

    private static string Porcentaje(
        int cantidad,
        int total)
    {
        return total == 0
            ? "0 %"
            : ((double)cantidad / total * 100)
                .ToString("N1", Cultura) + " %";
    }

    private record ClienteDia(
        DateTime Fecha,
        long Cantidad
    );

    private record PagoDia(
        DateTime Fecha,
        long Cantidad,
        decimal Total
    );

    private record AuditoriaModulo(
        string Modulo,
        long Cantidad
    );
}