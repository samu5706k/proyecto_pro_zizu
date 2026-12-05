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
    private readonly string _conexion;

    public EstadisticasController(
        ClienteRepositorio clientes,
        IConfiguration configuration)
    {
        _clientes = clientes;

        _conexion = configuration.GetConnectionString("Gimnasio")
            ?? throw new InvalidOperationException(
                "Falta la conexión Gimnasio.");
    }

    [HttpGet]
    public IActionResult Index(int k = 2)
    {
        // 1. Establecer el periodo de seis meses
        DateTime hoy = DateTime.UtcNow.AddHours(-4).Date;

        DateTime inicio = new DateTime(
            hoy.Year, hoy.Month, 1).AddMonths(-5);

        var clientes = _clientes.ObtenerTodos();

        var modelo = new EstadisticasViewModel
        {
            Desde = inicio,
            Hasta = hoy,

            TotalClientes = clientes.Count,

            ClientesActivos = clientes.Count(c => c.Activo),

            PuedeVerIngresos =
                User.IsInRole("Medio") ||
                User.IsInRole("Completo"),

            K = Math.Clamp(k, 0, 20)
        };

        // Crear los seis meses que se mostrarán
        for (int i = 0; i < 6; i++)
        {
            modelo.Meses.Add(new ResumenMes
            {
                Fecha = inicio.AddMonths(i)
            });
        }

        // Conexión con la base de datos
        using var cn = new MySqlConnection(_conexion);
        cn.Open();

        // 2. Cantidad de inscripciones por mes
        // Utilizamos la tabla alimentada por el trigger
        using (var cmd = new MySqlCommand(@"
            SELECT
                YEAR(FechaRegistro) AS Anio,
                MONTH(FechaRegistro) AS Mes,
                COUNT(*) AS Cantidad
            FROM estadisticas_clientes
            WHERE FechaRegistro BETWEEN @Desde AND @Hasta
            GROUP BY YEAR(FechaRegistro), MONTH(FechaRegistro)
            ORDER BY Anio, Mes;", cn))
        {
            cmd.Parameters.AddWithValue("@Desde", inicio);
            cmd.Parameters.AddWithValue("@Hasta", hoy);

            using var reader = cmd.ExecuteReader();

            while (reader.Read())
            {
                var fecha = new DateTime(
                    reader.GetInt32("Anio"),
                    reader.GetInt32("Mes"),
                    1);

                modelo.Meses.First(m => m.Fecha == fecha)
                    .Inscripciones = reader.GetInt64("Cantidad");
            }
        }

        // 3. Cantidad de pagos e ingresos mensuales
        // Solo Medio y Completo pueden consultar los ingresos

        string columnaIngresos = modelo.PuedeVerIngresos
            ? ", SUM(TotalIngresos) AS Ingresos"
            : "";

        using (var cmd = new MySqlCommand($@"
            SELECT
                YEAR(Fecha) AS Anio,
                MONTH(Fecha) AS Mes,
                SUM(CantidadPagos) AS Cantidad
                {columnaIngresos}
            FROM estadisticas_pagos
            WHERE Fecha BETWEEN @Desde AND @Hasta
            GROUP BY YEAR(Fecha), MONTH(Fecha)
            ORDER BY Anio, Mes;", cn))
        {
            cmd.Parameters.AddWithValue("@Desde", inicio);
            cmd.Parameters.AddWithValue("@Hasta", hoy);

            using var reader = cmd.ExecuteReader();

            while (reader.Read())
            {
                modelo.TotalPagos += reader.GetInt64("Cantidad");

                if (modelo.PuedeVerIngresos)
                {
                    var fecha = new DateTime(
                        reader.GetInt32("Anio"),
                        reader.GetInt32("Mes"),
                        1);

                    modelo.Meses.First(m => m.Fecha == fecha)
                        .Ingresos = reader.GetDecimal("Ingresos");
                }
            }
        }

        modelo.Ingresos = modelo.Meses.Sum(m => m.Ingresos);

        // 4. Frecuencia absoluta de los métodos de pago

        using (var cmd = new MySqlCommand(@"
            SELECT
                Metodo,
                COUNT(*) AS Cantidad
            FROM pagos
            WHERE FechaPago BETWEEN @Desde AND @Hasta
            GROUP BY Metodo
            ORDER BY Cantidad DESC, Metodo;", cn))
        {
            cmd.Parameters.AddWithValue("@Desde", inicio);
            cmd.Parameters.AddWithValue("@Hasta", hoy);

            using var reader = cmd.ExecuteReader();

            while (reader.Read())
            {
                modelo.Metodos.Add(new FrecuenciaPago
                {
                    Metodo = reader.GetString("Metodo"),
                    Cantidad = reader.GetInt64("Cantidad")
                });
            }
        }

        // Frecuencia relativa = frecuencia absoluta / total

        long totalMetodos = modelo.Metodos.Sum(m => m.Cantidad);

        foreach (var metodo in modelo.Metodos)
        {
            metodo.FrecuenciaRelativa = totalMetodos == 0
                ? 0
                : (double)metodo.Cantidad / totalMetodos;
        }

        // 5. Distribución de Poisson
        // Calcular el promedio diario de inscripciones

        using (var cmd = new MySqlCommand(@"
            SELECT MIN(FechaRegistro)
            FROM estadisticas_clientes
            WHERE FechaRegistro <= @Hasta;", cn))
        {
            cmd.Parameters.AddWithValue("@Hasta", hoy);

            if (cmd.ExecuteScalar() is DateTime primera)
            {
                DateTime inicioObservacion =
                    primera.Date > inicio
                    ? primera.Date
                    : inicio;

                modelo.InicioPoisson = inicioObservacion;

                modelo.DiasPoisson =
                    (hoy - inicioObservacion).Days + 1;

                modelo.InscripcionesPoisson =
                    modelo.Meses.Sum(m => m.Inscripciones);

                // Lambda = inscripciones / días

                modelo.LambdaPoisson =
                    (double)modelo.InscripcionesPoisson
                    / modelo.DiasPoisson;

                modelo.Probabilidad = Poisson(
                    modelo.LambdaPoisson.Value,
                    modelo.K);
            }
        }

        // Enviar los resultados a la vista
        return View(modelo);
    }

    // Fórmula de la distribución de Poisson
    // P(X = k) = e^(-lambda) * lambda^k / k!

    private static double Poisson(double lambda, int k)
    {
        if (lambda == 0)
        {
            return k == 0 ? 1 : 0;
        }

        double factorial = 1;

        for (int i = 1; i <= k; i++)
        {
            factorial *= i;
        }

        return Math.Exp(-lambda)
            * Math.Pow(lambda, k)
            / factorial;
    }
}