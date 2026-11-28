using System.Security.Claims;
using AutoTaller.Datos.Entidades;
using AutoTaller.Negocio.Modelos;
using Microsoft.AspNetCore.Identity;

namespace AutoTaller.Negocio.Servicios;

public interface IServicioPerfil
{
    Task<PerfilUsuario?> ObtenerPerfilAsync(ClaimsPrincipal usuarioActual);
    Task<ResultadoOperacion> CambiarContrasenaAsync(ClaimsPrincipal usuarioActual, string contrasenaActual, string nuevaContrasena);
}

public class ServicioPerfil : IServicioPerfil
{
    private readonly UserManager<UsuarioAplicacion> _userManager;
    private readonly SignInManager<UsuarioAplicacion> _signInManager;

    public ServicioPerfil(UserManager<UsuarioAplicacion> userManager, SignInManager<UsuarioAplicacion> signInManager)
    {
        _userManager = userManager;
        _signInManager = signInManager;
    }

    public async Task<PerfilUsuario?> ObtenerPerfilAsync(ClaimsPrincipal usuarioActual)
    {
        // Siempre se usa el usuario de la cookie: nadie puede consultar el perfil de otro.
        var usuario = await _userManager.GetUserAsync(usuarioActual);
        if (usuario is null) return null;

        var roles = await _userManager.GetRolesAsync(usuario);
        return new PerfilUsuario(usuario.NombreCompleto, usuario.Email!, string.Join(", ", roles), usuario.FechaRegistroUtc);
    }

    public async Task<ResultadoOperacion> CambiarContrasenaAsync(ClaimsPrincipal usuarioActual, string contrasenaActual, string nuevaContrasena)
    {
        var usuario = await _userManager.GetUserAsync(usuarioActual);
        if (usuario is null)
            return ResultadoOperacion.Fallo("No se encontró el usuario de la sesión.");

        if (contrasenaActual == nuevaContrasena)
            return ResultadoOperacion.Fallo("La nueva contraseña debe ser diferente de la actual.");

        // ChangePasswordAsync verifica la contraseña actual; si es incorrecta NO modifica nada.
        var resultado = await _userManager.ChangePasswordAsync(usuario, contrasenaActual, nuevaContrasena);
        if (!resultado.Succeeded)
            return ResultadoOperacion.Fallo(resultado.Errores());

        // El cambio actualiza el SecurityStamp: se renueva la cookie de esta sesión
        // y las demás sesiones abiertas con la contraseña anterior quedan invalidadas.
        await _signInManager.RefreshSignInAsync(usuario);
        return ResultadoOperacion.Ok();
    }
}
