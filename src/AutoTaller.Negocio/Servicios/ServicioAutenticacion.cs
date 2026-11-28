using System.Net;
using System.Security.Claims;
using System.Text;
using AutoTaller.Datos;
using AutoTaller.Datos.Entidades;
using AutoTaller.Negocio.Interfaces;
using AutoTaller.Negocio.Modelos;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Logging;

namespace AutoTaller.Negocio.Servicios;

public interface IServicioAutenticacion
{
    Task<ResultadoOperacion> RegistrarAsync(string nombreCompleto, string email, string contrasena);
    Task<ResultadoLogin> IniciarSesionAsync(string email, string contrasena, bool recordarme);
    Task CerrarSesionAsync(ClaimsPrincipal usuarioActual);

    /// <param name="construirEnlace">Recibe (userId, tokenCodificado) y devuelve la URL absoluta del enlace.</param>
    Task SolicitarRecuperacionAsync(string email, Func<string, string, string> construirEnlace);
    Task<bool> EsTokenRecuperacionValidoAsync(string userId, string tokenCodificado);
    Task<ResultadoOperacion> RestablecerContrasenaAsync(string userId, string tokenCodificado, string nuevaContrasena);
}

public class ServicioAutenticacion : IServicioAutenticacion
{
    private readonly UserManager<UsuarioAplicacion> _userManager;
    private readonly SignInManager<UsuarioAplicacion> _signInManager;
    private readonly IEmailService _email;
    private readonly ILogger<ServicioAutenticacion> _logger;

    public ServicioAutenticacion(
        UserManager<UsuarioAplicacion> userManager,
        SignInManager<UsuarioAplicacion> signInManager,
        IEmailService email,
        ILogger<ServicioAutenticacion> logger)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _email = email;
        _logger = logger;
    }

    public async Task<ResultadoOperacion> RegistrarAsync(string nombreCompleto, string email, string contrasena)
    {
        var usuario = new UsuarioAplicacion
        {
            UserName = email.Trim(),
            Email = email.Trim(),
            NombreCompleto = nombreCompleto.Trim(),
            Habilitado = true,
            FechaRegistroUtc = DateTime.UtcNow
        };

        // CreateAsync valida correo único y política de contraseña, y guarda el hash (nunca el texto).
        var creacion = await _userManager.CreateAsync(usuario, contrasena);
        if (!creacion.Succeeded)
            return ResultadoOperacion.Fallo(creacion.Errores());

        // Regla de negocio: TODO registro público recibe el rol Cliente. Nunca Administrador.
        var rol = await _userManager.AddToRoleAsync(usuario, Roles.Cliente);
        if (!rol.Succeeded)
        {
            await _userManager.DeleteAsync(usuario);
            return ResultadoOperacion.Fallo(rol.Errores());
        }

        _logger.LogInformation("Nuevo usuario registrado con rol Cliente: {UserId}", usuario.Id);
        return ResultadoOperacion.Ok();
    }

    public async Task<ResultadoLogin> IniciarSesionAsync(string email, string contrasena, bool recordarme)
    {
        var usuario = await _userManager.FindByEmailAsync(email.Trim());
        if (usuario is null)
            return ResultadoLogin.CredencialesInvalidas;

        if (!usuario.Habilitado)
        {
            // Se comprueba la contraseña (contando fallos) antes de revelar que la cuenta está deshabilitada.
            var verificacion = await _signInManager.CheckPasswordSignInAsync(usuario, contrasena, lockoutOnFailure: true);
            if (verificacion.IsLockedOut) return ResultadoLogin.Bloqueado;
            return verificacion.Succeeded ? ResultadoLogin.Deshabilitado : ResultadoLogin.CredencialesInvalidas;
        }

        // isPersistent = recordarme -> cookie persistente; si es false, cookie de sesión.
        // lockoutOnFailure = true -> cuenta fallos y bloquea temporalmente según la política.
        var resultado = await _signInManager.PasswordSignInAsync(usuario, contrasena, recordarme, lockoutOnFailure: true);

        if (resultado.Succeeded) return ResultadoLogin.Exitoso;
        if (resultado.IsLockedOut)
        {
            _logger.LogWarning("Cuenta bloqueada temporalmente por intentos fallidos: {UserId}", usuario.Id);
            return ResultadoLogin.Bloqueado;
        }
        return ResultadoLogin.CredencialesInvalidas;
    }

    public async Task CerrarSesionAsync(ClaimsPrincipal usuarioActual)
    {
        var usuario = await _userManager.GetUserAsync(usuarioActual);
        if (usuario is not null)
        {
            // Cambiar el SecurityStamp invalida en el servidor cualquier copia de la cookie
            // (el validador de sello de seguridad la rechazará en la siguiente petición).
            await _userManager.UpdateSecurityStampAsync(usuario);
        }
        await _signInManager.SignOutAsync();
    }

    public async Task SolicitarRecuperacionAsync(string email, Func<string, string, string> construirEnlace)
    {
        var usuario = await _userManager.FindByEmailAsync(email.Trim());

        // Si no existe o está deshabilitado no se envía nada, pero el controlador
        // muestra el mismo mensaje para no revelar qué correos están registrados.
        if (usuario is null || !usuario.Habilitado)
        {
            _logger.LogInformation("Solicitud de recuperación para un correo no registrado o deshabilitado.");
            return;
        }

        // Token firmado con Data Protection, con vencimiento (TokenLifespan) y ligado al SecurityStamp:
        // al restablecer la contraseña el sello cambia y el token deja de ser válido (no reutilizable).
        var token = await _userManager.GeneratePasswordResetTokenAsync(usuario);
        var tokenCodificado = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
        var enlace = construirEnlace(usuario.Id, tokenCodificado);

        var nombre = WebUtility.HtmlEncode(usuario.NombreCompleto);
        var cuerpo = $"""
            <div style="font-family:Segoe UI,Arial,sans-serif;max-width:560px;margin:auto;color:#1f2937">
              <h2 style="color:#1d4ed8">AutoTaller · Recuperación de contraseña</h2>
              <p>Hola {nombre},</p>
              <p>Recibimos una solicitud para restablecer la contraseña de tu cuenta.
                 Haz clic en el botón para crear una nueva contraseña:</p>
              <p style="text-align:center;margin:28px 0">
                <a href="{enlace}" style="background:#1d4ed8;color:#fff;padding:12px 22px;border-radius:6px;text-decoration:none">
                  Restablecer contraseña
                </a>
              </p>
              <p>Este enlace vence en <strong>30 minutos</strong> y solo puede usarse una vez.</p>
              <p>Si no solicitaste este cambio, ignora este mensaje; tu contraseña seguirá igual.</p>
              <hr style="border:none;border-top:1px solid #e5e7eb">
              <p style="font-size:12px;color:#6b7280">Mensaje automático del módulo de autenticación de AutoTaller.</p>
            </div>
            """;

        await _email.EnviarAsync(usuario.Email!, "AutoTaller - Restablecer contraseña", cuerpo);
        _logger.LogInformation("Correo de recuperación enviado al usuario {UserId}", usuario.Id);
    }

    public async Task<bool> EsTokenRecuperacionValidoAsync(string userId, string tokenCodificado)
    {
        var usuario = await _userManager.FindByIdAsync(userId);
        var token = DecodificarToken(tokenCodificado);
        if (usuario is null || token is null) return false;

        return await _userManager.VerifyUserTokenAsync(
            usuario,
            _userManager.Options.Tokens.PasswordResetTokenProvider,
            UserManager<UsuarioAplicacion>.ResetPasswordTokenPurpose,
            token);
    }

    public async Task<ResultadoOperacion> RestablecerContrasenaAsync(string userId, string tokenCodificado, string nuevaContrasena)
    {
        var errorToken = new ErroresIdentidadEspanol().InvalidToken().Description;

        var usuario = await _userManager.FindByIdAsync(userId);
        var token = DecodificarToken(tokenCodificado);
        if (usuario is null || token is null)
            return ResultadoOperacion.Fallo(errorToken);

        // ResetPasswordAsync valida firma, vencimiento y SecurityStamp, aplica la política
        // de contraseña y actualiza el sello (lo que invalida el token para un segundo uso).
        var resultado = await _userManager.ResetPasswordAsync(usuario, token, nuevaContrasena);
        if (!resultado.Succeeded)
            return ResultadoOperacion.Fallo(resultado.Errores());

        // Tras recuperar la cuenta, se limpia el bloqueo temporal por intentos fallidos.
        await _userManager.ResetAccessFailedCountAsync(usuario);
        await _userManager.SetLockoutEndDateAsync(usuario, null);

        _logger.LogInformation("Contraseña restablecida para el usuario {UserId}", usuario.Id);
        return ResultadoOperacion.Ok();
    }

    private static string? DecodificarToken(string tokenCodificado)
    {
        if (string.IsNullOrWhiteSpace(tokenCodificado)) return null;
        try
        {
            return Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(tokenCodificado));
        }
        catch (FormatException)
        {
            return null;
        }
    }
}

internal static class IdentityResultExtensions
{
    public static IEnumerable<string> Errores(this IdentityResult resultado) =>
        resultado.Errors.Select(e => e.Description).Distinct();
}
