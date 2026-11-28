using System.Security.Claims;
using AutoTaller.Datos;
using AutoTaller.Negocio.Servicios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AutoTaller.Web.Controllers;

/// <summary>
/// Páginas administrativas. La restricción se aplica en el SERVIDOR con [Authorize(Roles)]:
/// un Cliente que escriba la URL o envíe el POST manualmente recibe "Acceso denegado" (403).
/// </summary>
[Authorize(Roles = Roles.Administrador)]
public class AdminController : Controller
{
    private readonly IServicioAdministracionUsuarios _admin;

    public AdminController(IServicioAdministracionUsuarios admin) => _admin = admin;

    private string IdActual => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    public async Task<IActionResult> Usuarios()
    {
        ViewData["IdActual"] = IdActual;
        return View(await _admin.ListarAsync());
    }

    [HttpPost]
    public async Task<IActionResult> CambiarRol(string id, string rol)
    {
        var resultado = await _admin.CambiarRolAsync(id, rol, IdActual);
        Notificar(resultado.Exitoso, $"Rol actualizado a {rol}.", resultado.Errores);
        return RedirectToAction(nameof(Usuarios));
    }

    [HttpPost]
    public async Task<IActionResult> CambiarEstado(string id, bool habilitar)
    {
        var resultado = await _admin.CambiarEstadoAsync(id, habilitar, IdActual);
        Notificar(resultado.Exitoso, habilitar ? "Cuenta habilitada." : "Cuenta deshabilitada.", resultado.Errores);
        return RedirectToAction(nameof(Usuarios));
    }

    private void Notificar(bool exito, string mensajeExito, IEnumerable<string> errores)
    {
        if (exito) TempData["Exito"] = mensajeExito;
        else TempData["Error"] = string.Join(" ", errores);
    }
}
