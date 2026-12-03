using gimnasio.Models;
using Microsoft.AspNetCore.Identity;
using MySqlConnector;

namespace gimnasio.Services;

public class LoginRepositorio
{
    private readonly string _conexion;

    private readonly PasswordHasher<Administrador>
        _hasher = new();

    public LoginRepositorio(IConfiguration configuration)
    {
        _conexion = configuration.GetConnectionString("Gimnasio")
            ?? throw new InvalidOperationException(
                "Falta la conexión Gimnasio.");
    }

    // VALIDAR CORREO Y CONTRASEÑA

    public Administrador? Validar(
        string email,
        string password,
        out int versionSesion)
    {
        versionSesion = 0;

        using var cn = new MySqlConnection(_conexion);
        cn.Open();

        using var cmd = new MySqlCommand(@"
            SELECT a.Id,
                   a.Nombre,
                   a.Apellido,
                   a.Ci,
                   a.Telefono,
                   a.Email,
                   a.Cargo,
                   a.NivelAcceso,
                   a.Activo,
                   c.PasswordHash,
                   c.VersionSesion
            FROM administradores a
            INNER JOIN credenciales_admin c
                ON c.AdministradorId = a.Id
            WHERE a.Email = @Email
              AND a.Activo = 1
            LIMIT 1;", cn);

        cmd.Parameters.AddWithValue(
            "@Email", email.Trim());

        using var reader = cmd.ExecuteReader();

        if (!reader.Read())
            return null;

        var admin = new Administrador
        {
            Id = reader.GetInt32("Id"),
            Nombre = reader.GetString("Nombre"),
            Apellido = reader.GetString("Apellido"),
            Ci = reader.GetString("Ci"),
            Telefono = reader.GetString("Telefono"),
            Email = reader.GetString("Email"),
            Cargo = reader.GetString("Cargo"),
            NivelAcceso = reader.GetString("NivelAcceso"),
            Activo = reader.GetBoolean("Activo")
        };

        string hash = reader.GetString("PasswordHash");

        var resultado = _hasher.VerifyHashedPassword(
            admin, hash, password);

        if (resultado == PasswordVerificationResult.Failed)
            return null;

        versionSesion = reader.GetInt32("VersionSesion");

        return admin;
    }

    // COMPATIBILIDAD CON LLAMADAS ANTERIORES

    public Administrador? Validar(
        string email, string password)
    {
        return Validar(email, password, out _);
    }

    // COMPROBAR QUE LA SESION SIGUE VIGENTE

    public bool SesionVigente(
        int id,
        string nivel,
        int versionSesion)
    {
        using var cn = new MySqlConnection(_conexion);
        cn.Open();

        using var cmd = new MySqlCommand(@"
            SELECT a.NivelAcceso
            FROM administradores a
            INNER JOIN credenciales_admin c
                ON c.AdministradorId = a.Id
            WHERE a.Id = @Id
              AND a.Activo = 1
              AND c.VersionSesion = @Version
            LIMIT 1;", cn);

        cmd.Parameters.AddWithValue("@Id", id);

        cmd.Parameters.AddWithValue(
            "@Version", versionSesion);

        var nivelActual = cmd.ExecuteScalar() as string;

        return string.Equals(
            nivelActual,
            nivel,
            StringComparison.Ordinal);
    }

    // CAMBIAR CONTRASEÑA

    public bool CambiarPassword(
        int id,
        int versionSesion,
        string passwordActual,
        string passwordNueva)
    {
        using var cn = new MySqlConnection(_conexion);
        cn.Open();

        using var transaccion = cn.BeginTransaction();

        string hashActual;
        Administrador admin;

        using (var cmd = new MySqlCommand(@"
            SELECT a.Id,
                   a.Nombre,
                   a.Apellido,
                   a.NivelAcceso,
                   c.PasswordHash,
                   c.VersionSesion
            FROM administradores a
            INNER JOIN credenciales_admin c
                ON c.AdministradorId = a.Id
            WHERE a.Id = @Id
              AND a.Activo = 1
            FOR UPDATE;", cn, transaccion))
        {
            cmd.Parameters.AddWithValue("@Id", id);

            using var reader = cmd.ExecuteReader();

            if (!reader.Read())
                return false;

            if (reader.GetInt32("VersionSesion") != versionSesion)
                return false;

            hashActual = reader.GetString("PasswordHash");

            admin = new Administrador
            {
                Id = reader.GetInt32("Id"),
                Nombre = reader.GetString("Nombre"),
                Apellido = reader.GetString("Apellido"),
                NivelAcceso = reader.GetString("NivelAcceso"),
                Activo = true
            };
        }

        var resultado = _hasher.VerifyHashedPassword(
            admin, hashActual, passwordActual);

        if (resultado == PasswordVerificationResult.Failed)
            return false;

        if (passwordActual == passwordNueva)
            return false;

        string nuevoHash = _hasher.HashPassword(
            admin, passwordNueva);

        using (var cmd = new MySqlCommand(@"
            UPDATE credenciales_admin
            SET PasswordHash = @Hash,
                VersionSesion = VersionSesion + 1
            WHERE AdministradorId = @Id
              AND VersionSesion = @Version;",
            cn, transaccion))
        {
            cmd.Parameters.AddWithValue("@Id", id);

            cmd.Parameters.AddWithValue("@Hash", nuevoHash);

            cmd.Parameters.AddWithValue(
                "@Version", versionSesion);

            if (cmd.ExecuteNonQuery() != 1)
                return false;
        }

        // GUARDAR LA ACTIVIDAD SIN REGISTRAR CONTRASEÑAS

        AuditoriaRepositorio.RegistrarInterno(
            cn,
            transaccion,
            new AuditoriaRegistro
            {
                AdministradorId = admin.Id,
                AdministradorNombre = admin.NombreCompleto,
                NivelAcceso = admin.NivelAcceso,
                Modulo = "Seguridad",
                Accion = "Cambio de contraseña",
                RegistroId = admin.Id,
                Detalle = "Cambió su propia contraseña."
            });

        transaccion.Commit();

        return true;
    }
}