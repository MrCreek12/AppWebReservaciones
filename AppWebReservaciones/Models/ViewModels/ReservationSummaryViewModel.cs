using AppWebReservaciones.Models.Dtos;

namespace AppWebReservaciones.Models.ViewModels
{
    public class ReservationSummaryViewModel
    {
        public ReservationDto Reservation { get; set; }
        public ClientDto Client { get; set; }
        public PackageDto Package { get; set; }
    }
}
