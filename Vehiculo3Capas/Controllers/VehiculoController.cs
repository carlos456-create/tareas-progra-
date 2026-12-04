using Microsoft.AspNetCore.Mvc;
using Vehiculo3CapasBM.Models;
using Vehiculo3CapasBM.Negocio;

namespace Vehiculo3CapasBM.Controllers
{
    public class VehiculoController : Controller
    {
        private const string Vista = "~/Views/Home/Index.cshtml";
        private readonly VehiculoServicio _servicio;

        public VehiculoController(VehiculoServicio servicio)
        {
            _servicio = servicio;
        }

        [HttpGet]
        public IActionResult Index(int? idEditar)
        {
            ViewBag.Lista = _servicio.Listar();

            if (idEditar.HasValue)
            {
                var encontrado = _servicio.Buscar(idEditar.Value);
                if (encontrado is null) return NotFound();
                return View(Vista, encontrado);
            }

            return View(Vista, new Vehiculo { Anio = DateTime.Now.Year });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Guardar(Vehiculo vehiculo)
        {
            if (ModelState.IsValid)
            {
                string? error = _servicio.Guardar(vehiculo);

                if (error is null)
                {
                    TempData["Mensaje"] = "Vehículo guardado correctamente";
                    return RedirectToAction(nameof(Index));
                }

                ModelState.AddModelError(string.Empty, error);
            }

            ViewBag.Lista = _servicio.Listar();
            return View(Vista, vehiculo);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Eliminar(int id)
        {
            bool eliminado = _servicio.Eliminar(id);
            TempData["Mensaje"] = eliminado ?
                "Vehiculo eliminado correctamente"
                :"No se encontro el vehiculo";
            return RedirectToAction(nameof(Index));
        }
    }
}
