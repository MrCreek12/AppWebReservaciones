using System.Threading.Tasks;

namespace AppWebReservaciones.Services
{
    public interface IEmailService
    {
        Task SendEmailWithAttachmentAsync(string to, string subject, string htmlBody, byte[] attachmentBytes, string attachmentFileName);
    }
}