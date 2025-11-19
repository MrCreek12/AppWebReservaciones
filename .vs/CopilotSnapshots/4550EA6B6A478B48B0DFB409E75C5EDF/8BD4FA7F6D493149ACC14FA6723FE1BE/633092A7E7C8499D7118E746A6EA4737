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

        [Required]
        public string PaymentMethod { get; set; }

        public string? CheckNumber { get; set; }
        public string? BankName { get; set; }

        // Para la vista - allow null to avoid implicit required validation
        public List<PackageDto>? Paquetes { get; set; }
    }
}
