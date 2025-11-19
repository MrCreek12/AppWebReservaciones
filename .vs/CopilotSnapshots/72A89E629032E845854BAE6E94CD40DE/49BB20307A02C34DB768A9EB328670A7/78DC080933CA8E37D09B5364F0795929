using System.ComponentModel.DataAnnotations;

namespace AppWebReservaciones.Models.Dtos
{
    public class ClientDto
    {
        public int Client_id { get; set; }

        // API expected properties - principales
        [Required(ErrorMessage = "La cédula es obligatoria")]
        public string NationalId { get; set; } = string.Empty;
        
        [Required(ErrorMessage = "El nombre es obligatorio")]
        public string FirstName { get; set; } = string.Empty;
        
        public string LastName { get; set; } = string.Empty;

        // Backwards-compatible properties (NO validar aquí, solo para compatibilidad)
        public string Cedula { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;

        [Phone(ErrorMessage = "El teléfono debe ser un formato válido")]
        public string Phone { get; set; } = string.Empty;
        
        [EmailAddress(ErrorMessage = "El email debe ser válido")]
        public string Email { get; set; } = string.Empty;
        
        public string Address { get; set; } = string.Empty;

        public DateTime RegisterDate { get; set; }
    }
}
