using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using AppWebReservaciones.Models.Dtos;

namespace AppWebReservaciones.Models.ViewModels
{
    public class CreateReservationViewModel
    {
        [Required]
        public string CedulaCliente { get; set; }

        [Required]
        public int Package_id { get; set; }

        [Required]
        public DateTime CheckIn { get; set; }

        [Range(1, 30)]
        public int Nights { get; set; }

        // Nuevo: número de personas (requerido por la API)
        [Required]
        [Range(1, 100, ErrorMessage = "El número de personas debe ser mayor a 0")]
        public int NumberOfPeople { get; set; } = 1;

        [Required]
        public string PaymentMethod { get; set; }

        public string? CheckNumber { get; set; }
        public string? BankName { get; set; }

        // Para la vista - allow null to avoid implicit required validation
        public List<PackageDto>? Paquetes { get; set; }
    }
}
