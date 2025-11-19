using AppWebReservaciones.Models.Dtos;

namespace AppWebReservaciones.Models.ViewModels
{
    public class SearchClientViewModel
    {
        public string Cedula { get; set; }
        public ClientDto? Client { get; set; }
    }
}
