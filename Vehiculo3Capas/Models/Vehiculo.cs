using System.ComponentModel.DataAnnotations;

namespace Vehiculo3CapasBM.Models
{
    public class Vehiculo
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "La placa es obligatoria")]
        [StringLength(10)]
        public string Placa { get; set; } = string.Empty;

        [Required(ErrorMessage = "La marca es obligatoria")]
        [StringLength(100)]
        public string Marca { get; set; } = string.Empty;

        [Required(ErrorMessage = "El modelo es obligatorio")]
        [StringLength(100)]
        public string Modelo { get; set; } = string.Empty;

        [Range(1900, 2100, ErrorMessage = "Año no válido")]
        [Display(Name = "Año")]
        public int Anio { get; set; }

        [Range(0, int.MaxValue, ErrorMessage = "El kilometraje no puede ser negativo")]
        public int Kilometraje { get; set; }

        public bool ExisteKilometraje()
        {
            return Kilometraje > 0;
        }
    }
}
