using gimnasio.Models;
using MySqlConnector;

namespace gimnasio.Services;

public class AuditoriaRepositorio
{
    private readonly string _conexion;

    public AuditoriaRepositorio(IConfiguration configuration)
    {
        _conexion = configuration.GetConnectionString("Gimnasio")
            ?? throw new InvalidOperationException(
                "Falta la conexión Gimnasio.");
    }

    public void Registrar(AuditoriaRegistro registro)
    {
        using var cn = new MySqlConnection(_conexion);
        cn.Open();

        RegistrarInterno(cn, null, registro);
    }

    internal static void RegistrarInterno(
        MySqlConnection cn,
        MySqlTransaction? transaccion,
        AuditoriaRegistro registro)
    {
        using var cmd = new MySqlCommand(@"
            INSERT INTO auditoria
            (
                AdministradorId,
                AdministradorNombre,
                NivelAcceso,
                Modulo,
                Accion,
                RegistroId,
                Detalle,
                FechaUtc
            )
            VALUES
            (
                @AdministradorId,
                @AdministradorNombre,
                @NivelAcceso,
                @Modulo,
                @Accion,
                @RegistroId,
                @Detalle,
                UTC_TIMESTAMP()
            );", cn, transaccion);

        cmd.Parameters.AddWithValue(
            "@AdministradorId", registro.AdministradorId);

        cmd.Parameters.AddWithValue(
            "@AdministradorNombre", registro.AdministradorNombre);

        cmd.Parameters.AddWithValue(
            "@NivelAcceso", registro.NivelAcceso);

        cmd.Parameters.AddWithValue(
            "@Modulo", registro.Modulo);

        cmd.Parameters.AddWithValue(
            "@Accion", registro.Accion);

        cmd.Parameters.AddWithValue(
            "@RegistroId",
            (object?)registro.RegistroId ?? DBNull.Value);

        cmd.Parameters.AddWithValue(
            "@Detalle", registro.Detalle);

        cmd.ExecuteNonQuery();
    }

    public List<AuditoriaRegistro> Buscar(
        string? buscar, int pagina)
    {
        using var cn = new MySqlConnection(_conexion);
        cn.Open();

        using var cmd = new MySqlCommand(@"
            SELECT *
            FROM auditoria
            WHERE
                @Buscar = ''
                OR AdministradorNombre LIKE @Texto
                OR NivelAcceso LIKE @Texto
                OR Modulo LIKE @Texto
                OR Accion LIKE @Texto
                OR CAST(RegistroId AS CHAR) LIKE @Texto
            ORDER BY Id DESC
            LIMIT 51 OFFSET @Offset;", cn);

        string texto = buscar?.Trim() ?? "";

        cmd.Parameters.AddWithValue("@Buscar", texto);

        cmd.Parameters.AddWithValue(
            "@Texto", $"%{texto}%");

        cmd.Parameters.AddWithValue(
            "@Offset", (pagina - 1) * 50);

        using var reader = cmd.ExecuteReader();

        var lista = new List<AuditoriaRegistro>();

        while (reader.Read())
        {
            lista.Add(new AuditoriaRegistro
            {
                Id = reader.GetInt64("Id"),

                AdministradorId =
                    reader.GetInt32("AdministradorId"),

                AdministradorNombre =
                    reader.GetString("AdministradorNombre"),

                NivelAcceso =
                    reader.GetString("NivelAcceso"),

                Modulo = reader.GetString("Modulo"),

                Accion = reader.GetString("Accion"),

                RegistroId =
                    reader.IsDBNull(reader.GetOrdinal("RegistroId"))
                        ? null
                        : reader.GetInt32("RegistroId"),

                Detalle = reader.GetString("Detalle"),

                FechaUtc = reader.GetDateTime("FechaUtc")
            });
        }

        return lista;
    }
}