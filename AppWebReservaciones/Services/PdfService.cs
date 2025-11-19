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
                    page.DefaultTextStyle(x => x.FontSize(10));

                    // HEADER
                    page.Header().Row(row =>
                    {
                        row.RelativeColumn().Column(col =>
                        {
                            col.Item().Text($"{data.Company?.Name ?? "BeachSA"}").SemiBold().FontSize(20);
                            col.Item().Text($"RUC/CED: 000-000-000").FontSize(9).FontColor(Colors.Grey.Medium);
                            if (!string.IsNullOrWhiteSpace(data.Company?.Address))
                                col.Item().Text($"Dirección: {data.Company.Address}").FontSize(9);
                            if (!string.IsNullOrWhiteSpace(data.Company?.Phone))
                                col.Item().Text($"Teléfono: {data.Company.Phone}").FontSize(9);
                            if (!string.IsNullOrWhiteSpace(data.Company?.Email))
                                col.Item().Text($"Email: {data.Company.Email}").FontSize(9);
                        });
                        row.RelativeColumn().Column(col =>
                        {
                            col.Item().AlignRight().Text("COMPROBANTE DE RESERVACIÓN").SemiBold().FontSize(14).FontColor(Colors.Blue.Medium);
                            col.Item().AlignRight().Text($"Reserva #{data.Metadata?.InvoiceNumber ?? "N/A"}").FontSize(11).SemiBold();
                            col.Item().AlignRight().Text($"Fecha de emisión: {data.Metadata?.IssueDate:dd/MM/yyyy}").FontSize(9);
                        });
                    });

                    // CONTENT
                    page.Content().Column(content =>
                    {
                        // CLIENT INFO
                        content.Item().Column(col =>
                        {
                            col.Item().Text("INFORMACIÓN DEL CLIENTE").SemiBold().FontSize(11).FontColor(Colors.Blue.Medium);
                            col.Item().PaddingTop(4).Text($"Nombre: {data.Client?.FullName ?? $"{data.Client?.FirstName} {data.Client?.LastName}"}").FontSize(10);
                            col.Item().Text($"Cédula: {data.Client?.NationalId ?? data.Client?.NationalId}").FontSize(10);
                            col.Item().Text($"Email: {data.Client?.Email ?? "N/A"}").FontSize(10);
                            col.Item().Text($"Teléfono: {data.Client?.Phone ?? "N/A"}").FontSize(10);
                            col.Item().Text($"Dirección: {data.Client?.Address ?? "N/A"}").FontSize(10);
                        });

                        content.Item().PaddingVertical(2).LineHorizontal(1);

                        // RESERVATION DETAILS
                        content.Item().Column(col =>
                        {
                            col.Item().Text("DETALLES DE LA RESERVACIÓN").SemiBold().FontSize(11).FontColor(Colors.Blue.Medium);
                            col.Item().PaddingTop(4).Text($"Paquete: {data.Reservation?.PackageName ?? "N/A"}").FontSize(10).SemiBold();
                            col.Item().Text($"Descripción: {data.Reservation?.PackageDescription ?? "N/A"}").FontSize(9).FontColor(Colors.Grey.Darken1);
                            col.Item().Text($"Precio Base: {(data.Reservation?.PackageBasePrice ?? 0):C2}").FontSize(10);
                            col.Item().PaddingTop(6).Text("Fechas de Estadía").SemiBold().FontSize(10).FontColor(Colors.Grey.Darken2);
                            col.Item().Text($"Check-in: {data.Reservation?.CheckIn:dddd, dd/MM/yyyy}").FontSize(10);
                            col.Item().Text($"Check-out: {data.Reservation?.CheckOut:dddd, dd/MM/yyyy}").FontSize(10);
                            col.Item().Text($"Noches: {data.Reservation?.Nights}").FontSize(10);
                        });

                        content.Item().PaddingVertical(2).LineHorizontal(1);

                        // FINANCIAL BREAKDOWN
                        content.Item().Column(col =>
                        {
                            col.Item().Text("DESGLOSE FINANCIERO").SemiBold().FontSize(11).FontColor(Colors.Blue.Medium);
                            col.Item().PaddingTop(4).Table(table =>
                            {
                                table.ColumnsDefinition(columns =>
                                {
                                    columns.RelativeColumn(2);
                                    columns.RelativeColumn(1);
                                });

                                // Header
                                table.Header(header =>
                                {
                                    header.Cell().Background(Colors.Blue.Lighten3).Padding(4).Text("Concepto").SemiBold().FontSize(9);
                                    header.Cell().Background(Colors.Blue.Lighten3).Padding(4).AlignRight().Text("Monto CRC").SemiBold().FontSize(9);
                                });

                                // Rows
                                table.Cell().Padding(4).Text("Subtotal").FontSize(9);
                                table.Cell().Padding(4).AlignRight().Text($"{data.Financial?.Subtotal:N2}").FontSize(9);

                                if (data.Financial?.DiscountAmount > 0)
                                {
                                    table.Cell().Padding(4).Text($"Descuento ({data.Financial.DiscountPercentage}%)").FontSize(9).FontColor(Colors.Green.Medium);
                                    table.Cell().Padding(4).AlignRight().Text($"-{data.Financial.DiscountAmount:N2}").FontSize(9).FontColor(Colors.Green.Medium);
                                }

                                table.Cell().Padding(4).Text($"Impuesto ({data.Financial?.TaxRate}%)").FontSize(9);
                                table.Cell().Padding(4).AlignRight().Text($"{data.Financial?.TaxAmount:N2}").FontSize(9);

                                // Total
                                table.Cell().Background(Colors.Grey.Lighten2).Padding(6).Text("TOTAL CRC").SemiBold().FontSize(10);
                                table.Cell().Background(Colors.Grey.Lighten2).Padding(6).AlignRight().Text($"{data.Financial?.TotalCRC:N2}").SemiBold().FontSize(10);

                                if (data.Financial?.ExchangeRate > 0 && data.Financial?.TotalUSD > 0)
                                {
                                    table.Cell().Padding(4).Text("Tipo de cambio").FontSize(9).FontColor(Colors.Grey.Medium);
                                    table.Cell().Padding(4).AlignRight().Text($"₡{data.Financial.ExchangeRate:N2} por $1").FontSize(9).FontColor(Colors.Grey.Medium);

                                    table.Cell().Background(Colors.Grey.Lighten2).Padding(6).Text("TOTAL USD").SemiBold().FontSize(10);
                                    table.Cell().Background(Colors.Grey.Lighten2).Padding(6).AlignRight().Text($"${data.Financial?.TotalUSD:N2}").SemiBold().FontSize(10);
                                }
                            });
                        });

                        content.Item().PaddingVertical(2).LineHorizontal(1);

                        // PAYMENT INFO
                        content.Item().Column(col =>
                        {
                            col.Item().Text("INFORMACIÓN DE PAGO").SemiBold().FontSize(11).FontColor(Colors.Blue.Medium);
                            col.Item().PaddingTop(4).Text($"Método de pago: {data.Payment?.PaymentMethod ?? "N/A"}").FontSize(10);
                            if (!string.IsNullOrWhiteSpace(data.Payment?.CheckNumber))
                                col.Item().Text($"Número de cheque: {data.Payment.CheckNumber}").FontSize(10);
                            if (!string.IsNullOrWhiteSpace(data.Payment?.BankName))
                                col.Item().Text($"Banco: {data.Payment.BankName}").FontSize(10);
                        });
                    });

                    // FOOTER
                    page.Footer().Column(col =>
                    {
                        col.Item().LineHorizontal(1);
                        col.Item().PaddingTop(4).Row(row =>
                        {
                            row.RelativeColumn().AlignLeft().Text("Este es un comprobante de reservación válido.").FontSize(8).FontColor(Colors.Grey.Medium);
                            row.RelativeColumn().AlignRight().Text($"Página 1 | Generado: {DateTime.Now:dd/MM/yyyy HH:mm:ss}").FontSize(8).FontColor(Colors.Grey.Medium);
                        });
                    });
                });
            });

            using var ms = new MemoryStream();
            doc.GeneratePdf(ms);
            ms.Position = 0;
            return ms.ToArray();
        }
    }
}