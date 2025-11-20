using System.ComponentModel.DataAnnotations;

namespace AppWebReservaciones.Models.Dtos
{
    public class PackageDto
    {
        public int Package_id { get; set; }
        [Required(ErrorMessage = "El nombre es obligatorio")]
        public string Name { get; set; }
        [Required(ErrorMessage = "La descripción es obligatoria")]
        public string Description { get; set; }
        [Range(0.01, double.MaxValue, ErrorMessage = "El precio base debe ser mayor que 0")]
        public decimal BasePrice { get; set; }

        [Required(ErrorMessage = "La categoría es obligatoria")]
        public string Category { get; set; }

        [Required(ErrorMessage = "El estado es obligatorio")]
        public string Status { get; set; }
    }
}
