using Microsoft.AspNetCore.Mvc;

namespace Vehiculo3CapasBM.Controllers
{
    public class HomeController : Controller
    {
        public IActionResult Index() => RedirectToAction("Index", "Vehiculo");

        public IActionResult Error() => Content("Ocurrió un error.");
    }
}
