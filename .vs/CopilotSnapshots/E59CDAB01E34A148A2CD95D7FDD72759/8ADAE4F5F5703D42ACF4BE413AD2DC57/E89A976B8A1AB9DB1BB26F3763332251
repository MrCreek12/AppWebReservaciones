using System.ComponentModel.DataAnnotations;

namespace AppWebReservaciones.Models.ViewModels
{
    public class CreateClientViewModel
    {
        [Required]
        public string Cedula { get; set; }

        [Required]
        public string Name { get; set; }

        [Required(ErrorMessage = "El apellido es obligatorio")]
        public string LastName { get; set; }

        public string Phone { get; set; }
        public string Email { get; set; }

        public string Address { get; set; }

        // Propiedades para el cliente encontrado en GoMeta
        public string FirstName { get; set; }
        public string NationalId { get; set; }
        public bool ClientFound { get; set; }
        public string SearchCedula { get; set; }
        public string SearchMessage { get; set; }
    }
}
