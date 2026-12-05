using gimnasio.Models;
using gimnasio.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MySqlConnector;

namespace gimnasio.Controllers;

[Authorize(Roles = "Administrador")]
public class EstadisticasController : Controller
{
    private readonly string _conexion;

    public EstadisticasController(IConfiguration configuration)
    {
        _conexion = configuration.GetConnectionString("Gimnasio")
            ?? throw new InvalidOperationException(
                "Falta la conexión Gimnasio.");
    }

    // Todas las consultas estadísticas se realizan mediante
    // procedimientos almacenados (ver procedimientos.sql).

    [HttpGet]
    public IActionResult Index(int k = 2)
    {
        // 1. Establecer el periodo de seis meses
        DateTime hoy = DateTime.UtcNow.AddHours(-4).Date;

        DateTime inicio = new DateTime(
            hoy.Year, hoy.Month, 1).AddMonths(-5);

        var modelo = new EstadisticasViewModel
        {
            Desde = inicio,
            Hasta = hoy,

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

        // 2. Total de clientes y clientes activos
        // CALL sp_resumen_clientes()

        using (var cmd = new MySqlCommand(
            "CALL sp_resumen_clientes();", cn))
        {
            using var reader = cmd.ExecuteReader();

            if (reader.Read())
            {
                modelo.TotalClientes =
                    Convert.ToInt32(reader["Total"]);

                modelo.ClientesActivos =
                    Convert.ToInt32(reader["Activos"]);
            }
        }

        // 3. Cantidad de inscripciones por mes
        // CALL sp_inscripciones_mensuales(desde, hasta)

        using (var cmd = new MySqlCommand(
            "CALL sp_inscripciones_mensuales(@Desde, @Hasta);", cn))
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

        // 4. Cantidad de pagos e ingresos mensuales
        // Solo Medio y Completo pueden consultar los ingresos
        // CALL sp_pagos_mensuales(desde, hasta, incluirIngresos)

        using (var cmd = new MySqlCommand(
            "CALL sp_pagos_mensuales(@Desde, @Hasta, @Incluir);", cn))
        {
            cmd.Parameters.AddWithValue("@Desde", inicio);
            cmd.Parameters.AddWithValue("@Hasta", hoy);

            cmd.Parameters.AddWithValue(
                "@Incluir", modelo.PuedeVerIngresos ? 1 : 0);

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

        // 5. Frecuencia absoluta de los métodos de pago
        // CALL sp_metodos_pago(desde, hasta)

        using (var cmd = new MySqlCommand(
            "CALL sp_metodos_pago(@Desde, @Hasta);", cn))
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

        // 6. Distribución de Poisson
        // CALL sp_poisson_parametros(desde, hasta)
        // devuelve el inicio de la observación, los días
        // observados y las inscripciones del periodo.

        using (var cmd = new MySqlCommand(
            "CALL sp_poisson_parametros(@Desde, @Hasta);", cn))
        {
            cmd.Parameters.AddWithValue("@Desde", inicio);
            cmd.Parameters.AddWithValue("@Hasta", hoy);

            using var reader = cmd.ExecuteReader();

            if (reader.Read())
            {
                modelo.InicioPoisson =
                    reader.GetDateTime("InicioObservacion");

                modelo.DiasPoisson =
                    Convert.ToInt32(reader["Dias"]);

                modelo.InscripcionesPoisson =
                    Convert.ToInt64(reader["Inscripciones"]);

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
