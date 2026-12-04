using Vehiculo3CapasBM.Datos;
using Vehiculo3CapasBM.Models;

namespace Vehiculo3CapasBM.Negocio
{
    public class VehiculoServicio
    {
        private readonly VehiculoRepositorio _repositorio;

        public VehiculoServicio(VehiculoRepositorio repositorio)
        {
            _repositorio = repositorio;
        }

        public List<Vehiculo> Listar()
        {
            return _repositorio.ObtenerVehiculos();
        }

        public Vehiculo? Buscar(int id) => _repositorio.buscarporid(id);

        // Devuelve null si se guardó bien, o un mensaje de error si no.
        public string? Guardar(Vehiculo vehiculo)
        {
            vehiculo.Placa = (vehiculo.Placa ?? "").Trim().ToUpperInvariant();
            vehiculo.Marca = (vehiculo.Marca ?? "").Trim();
            vehiculo.Modelo = (vehiculo.Modelo ?? "").Trim();

            if (_repositorio.ExistePlaca(vehiculo.Placa, vehiculo.Id))
            {
                return "Ya existe un vehículo con esa placa.";
            }

            if (vehiculo.Id == 0)
            {
                _repositorio.agregar(vehiculo);
            }
            else if (!_repositorio.actualizar(vehiculo))
            {
                return "No se encontró el vehículo a actualizar.";
            }

            return null;
        }

        public bool Eliminar(int id) => _repositorio.Eliminar(id);
    }
}
