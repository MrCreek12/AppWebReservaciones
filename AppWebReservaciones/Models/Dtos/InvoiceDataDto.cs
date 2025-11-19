using System;

namespace AppWebReservaciones.Models.Dtos
{
    public class InvoiceDataDto
    {
        public CompanyInfo Company { get; set; }
        public ClientInfo Client { get; set; }
        public ReservationInfo Reservation { get; set; }
        public FinancialBreakdown Financial { get; set; }
        public PaymentInfo Payment { get; set; }
        public InvoiceMetadata Metadata { get; set; }
    }

    public class CompanyInfo { public string Name { get; set; } public string Address { get; set; } public string Phone { get; set; } public string Email { get; set; } public string Website { get; set; } }
    public class ClientInfo { public int Client_id { get; set; } public string NationalId { get; set; } public string FirstName { get; set; } public string LastName { get; set; } public string FullName { get; set; } public string Email { get; set; } public string Phone { get; set; } public string Address { get; set; } }
    public class ReservationInfo { public int Reservation_id { get; set; } public DateTime ReservationDate { get; set; } public DateTime CheckIn { get; set; } public DateTime CheckOut { get; set; } public int Nights { get; set; } public string PackageName { get; set; } public string PackageDescription { get; set; } public string PackageCategory { get; set; } public decimal PackageBasePrice { get; set; } }
    public class FinancialBreakdown { public decimal Subtotal { get; set; } public decimal DiscountPercentage { get; set; } public decimal DiscountAmount { get; set; } public decimal SubtotalAfterDiscount { get; set; } public decimal TaxRate { get; set; } public decimal TaxAmount { get; set; } public decimal TotalCRC { get; set; } public decimal ExchangeRate { get; set; } public decimal TotalUSD { get; set; } }
    public class PaymentInfo { public string PaymentMethod { get; set; } public string CheckNumber { get; set; } public string BankName { get; set; } }
    public class InvoiceMetadata { public DateTime IssueDate { get; set; } public string InvoiceNumber { get; set; } public int ProcessedByUserId { get; set; } }
}