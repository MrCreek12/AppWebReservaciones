namespace AppWebMercantes.Models
{
    public class ReservacionesAPI
    {

        public HttpClient Iniciar()
        {
            //Variable para manejar la referencia de conexion con la API
            var client = new HttpClient();

            //Dirección base URL de la API
            client.BaseAddress = new Uri("http://ApiReservacionesProy.somee.com");
        

            return client; 

        }
    }
}
