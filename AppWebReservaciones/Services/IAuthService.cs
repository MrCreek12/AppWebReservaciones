namespace AppWebReservaciones.Services
{
    public interface IAuthService
    {
        Task<string?> LoginAsync(string username, string password);
        string? ExtractUserIdFromToken(string token);
    }
}
