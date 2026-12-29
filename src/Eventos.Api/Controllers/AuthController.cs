using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Eventos.Application.DTOs;
using Eventos.Application.Interfaces;
using Eventos.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Eventos.Api.Controllers;

[Route("api/auth")]
public class AuthController : ApiControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken cancellationToken)
    {
        var respuesta = await _authService.LoginAsync(request, cancellationToken);

        if (respuesta is null)
        {
            return Problema(
                StatusCodes.Status401Unauthorized,
                "CREDENCIALES_INVALIDAS",
                "Credenciales inválidas",
                "El correo o la contraseña son incorrectos.");
        }

        return Ok(respuesta);
    }

    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType(typeof(UsuarioSesionDto), StatusCodes.Status200OK)]
    public IActionResult Me()
    {
        var usuario = new UsuarioSesionDto
        {
            Id = int.Parse(User.FindFirstValue(JwtRegisteredClaimNames.Sub)!),
            Nombre = User.FindFirstValue(JwtRegisteredClaimNames.Name) ?? string.Empty,
            Email = User.FindFirstValue(JwtRegisteredClaimNames.Email) ?? string.Empty,
            Rol = Enum.Parse<RolUsuario>(User.FindFirstValue("role")!)
        };

        return Ok(usuario);
    }
}
