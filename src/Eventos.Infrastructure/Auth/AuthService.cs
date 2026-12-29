using Eventos.Application.DTOs;
using Eventos.Application.Interfaces;
using Eventos.Domain.Entities;
using Eventos.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Eventos.Infrastructure.Auth;

public class AuthService : IAuthService
{
    private readonly ApplicationDbContext _context;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly ILogger<AuthService> _logger;
    private readonly PasswordHasher<Usuario> _passwordHasher = new();

    public AuthService(ApplicationDbContext context, IJwtTokenService jwtTokenService, ILogger<AuthService> logger)
    {
        _context = context;
        _jwtTokenService = jwtTokenService;
        _logger = logger;
    }

    public async Task<LoginResponse?> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        var email = request.Email.Trim().ToLower();

        var usuario = await _context.Usuarios
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Email == email, cancellationToken);

        if (usuario is null)
        {
            _logger.LogWarning("Intento de inicio de sesión fallido para {Email}", email);
            return null;
        }

        var verificacion = _passwordHasher.VerifyHashedPassword(usuario, usuario.PasswordHash, request.Password);
        if (verificacion == PasswordVerificationResult.Failed)
        {
            _logger.LogWarning("Intento de inicio de sesión fallido para {Email}", usuario.Email);
            return null;
        }

        var (token, expira) = _jwtTokenService.GenerarToken(usuario);

        _logger.LogInformation("Inicio de sesión exitoso para {Email} con rol {Rol}", usuario.Email, usuario.Rol);

        return new LoginResponse
        {
            Token = token,
            ExpiraEnUtc = expira,
            Usuario = new UsuarioSesionDto
            {
                Id = usuario.Id,
                Nombre = usuario.Nombre,
                Email = usuario.Email,
                Rol = usuario.Rol
            }
        };
    }
}
