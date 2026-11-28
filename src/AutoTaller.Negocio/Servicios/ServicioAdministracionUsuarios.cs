using AutoTaller.Datos;
using AutoTaller.Datos.Entidades;
using AutoTaller.Negocio.Modelos;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace AutoTaller.Negocio.Servicios;

public interface IServicioAdministracionUsuarios
{
    Task<IReadOnlyList<UsuarioResumen>> ListarAsync();
    Task<ResultadoOperacion> CambiarRolAsync(string idUsuario, string nuevoRol, string idAdministradorActual);
    Task<ResultadoOperacion> CambiarEstadoAsync(string idUsuario, bool habilitar, string idAdministradorActual);
}

public class ServicioAdministracionUsuarios : IServicioAdministracionUsuarios
{
    private readonly UserManager<UsuarioAplicacion> _userManager;
    private readonly AppDbContext _db;
    private readonly ILogger<ServicioAdministracionUsuarios> _logger;

    public ServicioAdministracionUsuarios(UserManager<UsuarioAplicacion> userManager, AppDbContext db, ILogger<ServicioAdministracionUsuarios> logger)
    {
        _userManager = userManager;
        _db = db;
        _logger = logger;
    }

    public async Task<IReadOnlyList<UsuarioResumen>> ListarAsync()
    {
        var ahora = DateTimeOffset.UtcNow;

        // Una sola consulta: usuarios con su rol (cada usuario tiene un único rol en este módulo).
        var consulta =
            from u in _db.Users.AsNoTracking()
            let rol = (from ur in _db.UserRoles
                       join r in _db.Roles on ur.RoleId equals r.Id
                       where ur.UserId == u.Id
                       select r.Name).FirstOrDefault()
            orderby u.FechaRegistroUtc
            select new UsuarioResumen(
                u.Id,
                u.NombreCompleto,
                u.Email!,
                rol ?? "(sin rol)",
                u.Habilitado,
                u.LockoutEnd != null && u.LockoutEnd > ahora,
                u.FechaRegistroUtc);

        return await consulta.ToListAsync();
    }

    public async Task<ResultadoOperacion> CambiarRolAsync(string idUsuario, string nuevoRol, string idAdministradorActual)
    {
        if (!Roles.Todos.Contains(nuevoRol))
            return ResultadoOperacion.Fallo("El rol indicado no existe.");

        var usuario = await _userManager.FindByIdAsync(idUsuario);
        if (usuario is null)
            return ResultadoOperacion.Fallo("El usuario no existe.");

        var rolesActuales = await _userManager.GetRolesAsync(usuario);
        if (rolesActuales.Count == 1 && rolesActuales[0] == nuevoRol)
            return ResultadoOperacion.Fallo($"El usuario ya tiene el rol {nuevoRol}.");

        // Regla: no se puede dejar al sistema sin ningún administrador activo.
        var pierdeAdmin = rolesActuales.Contains(Roles.Administrador) && nuevoRol != Roles.Administrador;
        if (pierdeAdmin && usuario.Habilitado && await ContarAdministradoresActivosAsync() <= 1)
            return ResultadoOperacion.Fallo("No se puede quitar el rol al último administrador activo.");

        var quitar = await _userManager.RemoveFromRolesAsync(usuario, rolesActuales);
        if (!quitar.Succeeded) return ResultadoOperacion.Fallo(quitar.Errores());

        var agregar = await _userManager.AddToRoleAsync(usuario, nuevoRol);
        if (!agregar.Succeeded) return ResultadoOperacion.Fallo(agregar.Errores());

        // Invalida la cookie actual del usuario afectado: en su próxima petición deberá
        // iniciar sesión de nuevo y obtendrá los permisos del nuevo rol.
        await _userManager.UpdateSecurityStampAsync(usuario);

        _logger.LogInformation("Admin {AdminId} cambió el rol de {UserId} a {Rol}", idAdministradorActual, usuario.Id, nuevoRol);
        return ResultadoOperacion.Ok();
    }

    public async Task<ResultadoOperacion> CambiarEstadoAsync(string idUsuario, bool habilitar, string idAdministradorActual)
    {
        var usuario = await _userManager.FindByIdAsync(idUsuario);
        if (usuario is null)
            return ResultadoOperacion.Fallo("El usuario no existe.");

        if (usuario.Habilitado == habilitar)
            return ResultadoOperacion.Fallo(habilitar ? "La cuenta ya está habilitada." : "La cuenta ya está deshabilitada.");

        if (!habilitar)
        {
            if (usuario.Id == idAdministradorActual)
                return ResultadoOperacion.Fallo("No puede deshabilitar su propia cuenta.");

            if (await _userManager.IsInRoleAsync(usuario, Roles.Administrador) && await ContarAdministradoresActivosAsync() <= 1)
                return ResultadoOperacion.Fallo("No se puede deshabilitar al último administrador activo.");
        }

        usuario.Habilitado = habilitar;
        var actualizar = await _userManager.UpdateAsync(usuario);
        if (!actualizar.Succeeded) return ResultadoOperacion.Fallo(actualizar.Errores());

        // Al deshabilitar, el cambio de sello expulsa al usuario en su siguiente petición.
        await _userManager.UpdateSecurityStampAsync(usuario);

        _logger.LogInformation("Admin {AdminId} {Accion} la cuenta {UserId}", idAdministradorActual, habilitar ? "habilitó" : "deshabilitó", usuario.Id);
        return ResultadoOperacion.Ok();
    }

    private async Task<int> ContarAdministradoresActivosAsync()
    {
        var admins = await _userManager.GetUsersInRoleAsync(Roles.Administrador);
        return admins.Count(a => a.Habilitado);
    }
}
