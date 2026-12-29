namespace Eventos.Application.DTOs;

public class LoginResponse
{
    public string Token { get; set; } = string.Empty;
    public DateTime ExpiraEnUtc { get; set; }
    public UsuarioSesionDto Usuario { get; set; } = null!;
}
