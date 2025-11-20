using Newtonsoft.Json;

namespace AppWebReservaciones.Models.Dtos
{
    public class ReservationDto
    {
        public int Reservation_id { get; set; }
        public int Client_id { get; set; }
        public int Package_id { get; set; }
        public int User_id { get; set; }

        public DateTime ReservationDate { get; set; }
        public DateTime CheckIn { get; set; }
        public DateTime CheckOut { get; set; }

        public int Nights { get; set; }
        public int NumberOfPeople { get; set; } // added to allow editing number of people
        public decimal Subtotal { get; set; }
        public decimal Discount { get; set; }
        public decimal Tax { get; set; }
        public decimal TotalCRC { get; set; }
        public decimal TotalUSD { get; set; }
        public decimal ExchangeRate { get; set; }

        public string PaymentMethod { get; set; }
        public string? CheckNumber { get; set; }
        public string? BankName { get; set; }

        // Make nested objects nullable to avoid implicit required validation on form post
        public ClientDto? Client { get; set; }
        public PackageDto? Package { get; set; }
        public List<PaymentDto>? Payments { get; set; }

        [JsonProperty("deposit")]
        public decimal Prima { get; set; } // Mapeado desde 'deposit' en la base de datos
    }
}
