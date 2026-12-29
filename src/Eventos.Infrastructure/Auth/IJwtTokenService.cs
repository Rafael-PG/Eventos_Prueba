using Eventos.Domain.Entities;

namespace Eventos.Infrastructure.Auth;

public interface IJwtTokenService
{
    (string Token, DateTime ExpiraEnUtc) GenerarToken(Usuario usuario);
}
