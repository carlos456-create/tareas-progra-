using AutoTaller.Negocio.Modelos;
using AutoTaller.Negocio.Servicios;
using AutoTaller.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AutoTaller.Web.Controllers;

/// <summary>
/// Presentación: recibe formularios, valida ModelState y delega TODA la lógica
/// en IServicioAutenticacion (capa de negocio). No accede a la base de datos.
/// </summary>
[AllowAnonymous]
public class CuentaController : Controller
{
    private const string MensajeLoginGenerico = "Correo o contraseña incorrectos.";
    private readonly IServicioAutenticacion _autenticacion;
    private readonly ILogger<CuentaController> _logger;

    public CuentaController(IServicioAutenticacion autenticacion, ILogger<CuentaController> logger)
    {
        _autenticacion = autenticacion;
        _logger = logger;
    }

    // ───────────── Registro ─────────────
    [HttpGet]
    public IActionResult Registro()
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToAction("Index", "AreaPersonal");
        return View();
    }

    [HttpPost]
    [EnableRateLimiting("autenticacion")]
    public async Task<IActionResult> Registro(RegistroViewModel modelo)
    {
        if (!ModelState.IsValid) return View(modelo);

        var resultado = await _autenticacion.RegistrarAsync(modelo.NombreCompleto, modelo.Email, modelo.Contrasena);
        if (!resultado.Exitoso)
        {
            foreach (var error in resultado.Errores) ModelState.AddModelError(string.Empty, error);
            return View(modelo);
        }

        TempData["Exito"] = "Cuenta creada correctamente. Ya puede iniciar sesión.";
        return RedirectToAction(nameof(Login));
    }

    // ───────────── Login / Logout ─────────────
    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToAction("Index", "AreaPersonal");
        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [EnableRateLimiting("autenticacion")]
    public async Task<IActionResult> Login(LoginViewModel modelo)
    {
        if (!ModelState.IsValid) return View(modelo);

        var resultado = await _autenticacion.IniciarSesionAsync(modelo.Email, modelo.Contrasena, modelo.Recordarme);
        switch (resultado)
        {
            case ResultadoLogin.Exitoso:
                // Url.IsLocalUrl evita redirecciones abiertas hacia sitios externos.
                if (!string.IsNullOrEmpty(modelo.ReturnUrl) && Url.IsLocalUrl(modelo.ReturnUrl))
                    return LocalRedirect(modelo.ReturnUrl);
                return RedirectToAction("Index", "AreaPersonal");

            case ResultadoLogin.Bloqueado:
                ModelState.AddModelError(string.Empty,
                    "Por seguridad, el acceso está bloqueado temporalmente debido a varios intentos fallidos. Intente de nuevo en unos minutos.");
                break;

            case ResultadoLogin.Deshabilitado:
                ModelState.AddModelError(string.Empty, "Esta cuenta ha sido deshabilitada. Contacte con el administrador.");
                break;

            default:
                ModelState.AddModelError(string.Empty, MensajeLoginGenerico);
                break;
        }
        modelo.Contrasena = string.Empty;
        return View(modelo);
    }

    [HttpPost]
    [Authorize]
    public async Task<IActionResult> Logout()
    {
        await _autenticacion.CerrarSesionAsync(User);
        TempData["Exito"] = "Sesión cerrada correctamente.";
        return RedirectToAction(nameof(Login));
    }

    // ───────────── Recuperación de contraseña ─────────────
    [HttpGet]
    public IActionResult OlvideContrasena() => View();

    [HttpPost]
    [EnableRateLimiting("autenticacion")]
    public async Task<IActionResult> OlvideContrasena(OlvideContrasenaViewModel modelo)
    {
        if (!ModelState.IsValid) return View(modelo);

        try
        {
            await _autenticacion.SolicitarRecuperacionAsync(modelo.Email, (userId, token) =>
                // Enlace absoluto con el esquema y host de la petición actual (https://localhost:7137/... en local).
                Url.Action(nameof(Restablecer), "Cuenta", new { userId, token }, Request.Scheme)!);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al enviar el correo de recuperación.");
            ModelState.AddModelError(string.Empty, "No se pudo enviar el correo en este momento. Intente más tarde.");
            return View(modelo);
        }

        // Mismo mensaje exista o no el correo (no se revelan cuentas registradas).
        return RedirectToAction(nameof(OlvideContrasenaConfirmacion));
    }

    [HttpGet]
    public IActionResult OlvideContrasenaConfirmacion() => View();

    [HttpGet]
    public async Task<IActionResult> Restablecer(string? userId, string? token)
    {
        if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(token)
            || !await _autenticacion.EsTokenRecuperacionValidoAsync(userId, token))
        {
            return View("EnlaceInvalido");
        }
        return View(new RestablecerContrasenaViewModel { UserId = userId, Token = token });
    }

    [HttpPost]
    [EnableRateLimiting("autenticacion")]
    public async Task<IActionResult> Restablecer(RestablecerContrasenaViewModel modelo)
    {
        if (!ModelState.IsValid) return View(modelo);

        var resultado = await _autenticacion.RestablecerContrasenaAsync(modelo.UserId, modelo.Token, modelo.NuevaContrasena);
        if (!resultado.Exitoso)
        {
            foreach (var error in resultado.Errores) ModelState.AddModelError(string.Empty, error);
            return View(modelo);
        }

        TempData["Exito"] = "Contraseña restablecida. Inicie sesión con su nueva contraseña.";
        return RedirectToAction(nameof(Login));
    }

    // ───────────── Acceso denegado ─────────────
    [HttpGet]
    public IActionResult AccesoDenegado(string? returnUrl = null)
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }
}
