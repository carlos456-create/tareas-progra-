using AutoTaller.Negocio.Servicios;
using AutoTaller.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AutoTaller.Web.Controllers;

/// <summary>Perfil propio: siempre opera sobre el usuario de la cookie, nunca sobre un id recibido.</summary>
[Authorize]
public class PerfilController : Controller
{
    private readonly IServicioPerfil _perfil;

    public PerfilController(IServicioPerfil perfil) => _perfil = perfil;

    public async Task<IActionResult> Index()
    {
        var perfil = await _perfil.ObtenerPerfilAsync(User);
        if (perfil is null) return RedirectToAction("Login", "Cuenta");
        return View(perfil);
    }

    [HttpGet]
    public IActionResult CambiarContrasena() => View();

    [HttpPost]
    public async Task<IActionResult> CambiarContrasena(CambiarContrasenaViewModel modelo)
    {
        if (!ModelState.IsValid) return View(modelo);

        var resultado = await _perfil.CambiarContrasenaAsync(User, modelo.ContrasenaActual, modelo.NuevaContrasena);
        if (!resultado.Exitoso)
        {
            foreach (var error in resultado.Errores) ModelState.AddModelError(string.Empty, error);
            return View(new CambiarContrasenaViewModel());
        }

        TempData["Exito"] = "Contraseña actualizada correctamente.";
        return RedirectToAction(nameof(Index));
    }
}
