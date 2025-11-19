namespace AppWebReservaciones.Models.Dtos
{
    public class PaymentDto
    {
        public int Payment_id { get; set; }
        public decimal Amount { get; set; }
        public string Method { get; set; }
        public string? CheckNumber { get; set; }
        public string? BankName { get; set; }
    }
}
