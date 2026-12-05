namespace gimnasio.Models;

public class EstadisticasViewModel
{
    public DateTime Desde { get; set; }
    public DateTime Hasta { get; set; }

    public int TotalClientes { get; set; }
    public int ClientesActivos { get; set; }

    public int ClientesInactivos => TotalClientes - ClientesActivos;

    public long TotalPagos { get; set; }
    public decimal Ingresos { get; set; }

    public bool PuedeVerIngresos { get; set; }

    public List<ResumenMes> Meses { get; set; } = new();
    public List<FrecuenciaPago> Metodos { get; set; } = new();

    // Variables para la distribución de Poisson
    public DateTime? InicioPoisson { get; set; }
    public long InscripcionesPoisson { get; set; }
    public int DiasPoisson { get; set; }
    public double? LambdaPoisson { get; set; }
    public int K { get; set; } = 2;
    public double? Probabilidad { get; set; }
}

public class ResumenMes
{
    public DateTime Fecha { get; set; }
    public long Inscripciones { get; set; }
    public decimal Ingresos { get; set; }
}

public class FrecuenciaPago
{
    public string Metodo { get; set; } = "";
    public long Cantidad { get; set; }

    public double FrecuenciaRelativa { get; set; }

    public double Porcentaje => FrecuenciaRelativa * 100;
}