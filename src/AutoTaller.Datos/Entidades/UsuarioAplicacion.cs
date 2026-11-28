using Microsoft.AspNetCore.Identity;

namespace AutoTaller.Datos.Entidades;

/// <summary>
/// Usuario del sistema. Hereda de IdentityUser, que ya incluye correo,
/// PasswordHash (PBKDF2 con sal), SecurityStamp, contador de fallos y bloqueo.
/// </summary>
public class UsuarioAplicacion : IdentityUser
{
    public string NombreCompleto { get; set; } = string.Empty;

    /// <summary>Si es false, el administrador deshabilitó la cuenta y no puede iniciar sesión.</summary>
    public bool Habilitado { get; set; } = true;

    public DateTime FechaRegistroUtc { get; set; } = DateTime.UtcNow;
}
