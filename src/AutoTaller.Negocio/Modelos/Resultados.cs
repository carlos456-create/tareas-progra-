namespace AutoTaller.Negocio.Modelos;

/// <summary>Resultado genérico de una operación de negocio.</summary>
public class ResultadoOperacion
{
    public bool Exitoso { get; private init; }
    public IReadOnlyList<string> Errores { get; private init; } = Array.Empty<string>();

    public static ResultadoOperacion Ok() => new() { Exitoso = true };
    public static ResultadoOperacion Fallo(params string[] errores) => new() { Exitoso = false, Errores = errores };
    public static ResultadoOperacion Fallo(IEnumerable<string> errores) => new() { Exitoso = false, Errores = errores.ToList() };
}

public enum ResultadoLogin
{
    Exitoso,
    CredencialesInvalidas,   // mensaje genérico: no se revela si el correo existe
    Bloqueado,               // bloqueo temporal por intentos fallidos
    Deshabilitado            // el administrador deshabilitó la cuenta
}

public record UsuarioResumen(
    string Id,
    string NombreCompleto,
    string Email,
    string Rol,
    bool Habilitado,
    bool BloqueadoTemporalmente,
    DateTime FechaRegistroUtc);

public record PerfilUsuario(
    string NombreCompleto,
    string Email,
    string Rol,
    DateTime FechaRegistroUtc);
