namespace AppWebReservaciones.Models
{
    public class SecurityAPI
    {

        public HttpClient Iniciar()
        {
            //Variable para manejar la referencia de conexion con la API
            var client = new HttpClient();

            //Dirección base URL de la API
            client.BaseAddress = new Uri("http://APISecurityProy.somee.com");
        

            return client; 

        }
    }
}
