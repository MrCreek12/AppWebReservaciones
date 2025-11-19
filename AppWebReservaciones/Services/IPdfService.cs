using AppWebReservaciones.Models.Dtos;

namespace AppWebReservaciones.Services
{
    public interface IPdfService
    {
        byte[] GenerateReservationPdf(InvoiceDataDto data);
    }
}