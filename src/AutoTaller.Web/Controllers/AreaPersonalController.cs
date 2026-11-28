using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AutoTaller.Web.Controllers;

/// <summary>Área personal: accesible para cualquier usuario autenticado (Cliente o Administrador).</summary>
[Authorize]
public class AreaPersonalController : Controller
{
    public IActionResult Index() => View();
}
