using System;
using System.IO;
using AppWebReservaciones.Models.Dtos;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;
using QuestPDF.Helpers;

namespace AppWebReservaciones.Services
{
    public class PdfService : IPdfService
    {
        public byte[] GenerateReservationPdf(InvoiceDataDto data)
        {
            QuestPDF.Settings.License = LicenseType.Community;

            var doc = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(20);
                    page.DefaultTextStyle(x => x.FontSize(12));
                    page.Header().Text($"{data.Company?.Name} - Reserva {data.Metadata?.InvoiceNumber}").SemiBold().FontSize(16);
                    page.Content().Column(col =>
                    {
                        col.Item().Text($"Cliente: {data.Client?.FullName}  |  Email: {data.Client?.Email}");
                        col.Item().Text($"Paquete: {data.Reservation?.PackageName}");
                        col.Item().Text($"Descripción: {data.Reservation?.PackageDescription}");
                        col.Item().Text($"Check-in: {data.Reservation?.CheckIn:yyyy-MM-dd}  Check-out: {data.Reservation?.CheckOut:yyyy-MM-dd}");
                        col.Item().Text($"Noches: {data.Reservation?.Nights}");
                        col.Item().LineHorizontal(1);
                        col.Item().Text($"Subtotal: {data.Financial?.Subtotal:C2} CRC");
                        col.Item().Text($"Descuento: {data.Financial?.DiscountAmount:C2} CRC");
                        col.Item().Text($"Impuesto ({data.Financial?.TaxRate}%): {data.Financial?.TaxAmount:C2} CRC");
                        col.Item().Text($"Total: {data.Financial?.TotalCRC:C2} CRC  /  {data.Financial?.TotalUSD:C2} USD");
                        col.Item().PaddingTop(8).Text($"Factura: {data.Metadata?.InvoiceNumber}  |  Fecha emisión: {data.Metadata?.IssueDate:yyyy-MM-dd}");
                    });
                    page.Footer().AlignCenter().Text($"Generado: {DateTime.UtcNow:yyyy-MM-dd HH:mm} UTC");
                });
            });

            using var ms = new MemoryStream();
            doc.GeneratePdf(ms);
            return ms.ToArray();
        }
    }
}