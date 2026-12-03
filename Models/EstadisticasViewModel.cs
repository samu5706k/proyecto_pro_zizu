namespace gimnasio.Models;

public class EstadisticasViewModel
{
    public string Periodo { get; set; } = "mes";

    public DateTime Desde { get; set; }

    public DateTime Hasta { get; set; }

    public DateTime Hoy { get; set; }

    public string? Mensaje { get; set; }

    public List<EstadisticaSeccion> Secciones { get; set; }
        = new();

    // DISTRIBUCION DE POISSON

    public double? LambdaPoisson { get; set; }

    public long InscripcionesPoisson { get; set; }

    public int DiasPoisson { get; set; }

    public DateTime? InicioPoisson { get; set; }
}

public class EstadisticaSeccion
{
    public string Id { get; set; } = "";

    public string Titulo { get; set; } = "";

    public string Icono { get; set; } = "";

    public string Descripcion { get; set; } = "";

    public List<EstadisticaTarjeta> Tarjetas { get; set; }
        = new();

    public List<EstadisticaGrafica> Graficas { get; set; }
        = new();
}

public record EstadisticaTarjeta(
    string Titulo,
    string Valor,
    string Icono,
    string Color,
    string Detalle = ""
);

public record EstadisticaSerie(
    string Nombre,
    decimal[] Valores
);

public record EstadisticaGrafica(
    string Titulo,
    string Tipo,
    string[] Etiquetas,
    List<EstadisticaSerie> Series,
    string Unidad = "",
    string Descripcion = ""
);

// Compatibilidad con el modelo anterior

public class EstadisticaItem
{
    public string Nombre { get; set; } = "";

    public int Cantidad { get; set; }
}