namespace gimnasio.Models;

public class AuditoriaRegistro
{
    public long Id { get; set; }

    public int AdministradorId { get; set; }

    public string AdministradorNombre { get; set; } = "";

    public string NivelAcceso { get; set; } = "";

    public string Modulo { get; set; } = "";

    public string Accion { get; set; } = "";

    public int? RegistroId { get; set; }

    public string Detalle { get; set; } = "";

    public DateTime FechaUtc { get; set; }

    // Hora de Bolivia: UTC-4
    public DateTime FechaBolivia =>
        FechaUtc.AddHours(-4);
}