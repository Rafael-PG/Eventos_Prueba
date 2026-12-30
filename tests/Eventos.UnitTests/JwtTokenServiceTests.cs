using System.IdentityModel.Tokens.Jwt;
using System.Text;
using Eventos.Domain.Entities;
using Eventos.Domain.Enums;
using Eventos.Infrastructure.Auth;
using Microsoft.IdentityModel.Tokens;

namespace Eventos.UnitTests;

public class JwtTokenServiceTests
{
    private static readonly JwtSettings Settings = new()
    {
        Key = "ClaveDePruebaParaFirmarTokensJWT2026!Segura",
        Issuer = "Eventos.Api",
        Audience = "Eventos.Web",
        ExpirationMinutes = 60
    };

    private static Usuario CrearUsuario(RolUsuario rol = RolUsuario.Vendedor) => new()
    {
        Id = 7,
        Nombre = "Vendedor Uno",
        Email = "vendedor@gmail.com",
        Rol = rol
    };

    [Fact]
    public void GenerarToken_IncluyeLosClaimsDelUsuarioYDelRol()
    {
        var servicio = new JwtTokenService(Settings);
        var usuario = CrearUsuario();

        var (token, _) = servicio.GenerarToken(usuario);
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);

        Assert.Equal("7", jwt.Claims.First(c => c.Type == JwtRegisteredClaimNames.Sub).Value);
        Assert.Equal("Vendedor Uno", jwt.Claims.First(c => c.Type == JwtRegisteredClaimNames.Name).Value);
        Assert.Equal("vendedor@gmail.com", jwt.Claims.First(c => c.Type == JwtRegisteredClaimNames.Email).Value);
        Assert.Equal("Vendedor", jwt.Claims.First(c => c.Type == "role").Value);
    }

    [Fact]
    public void GenerarToken_ExpiraEnLosMinutosConfigurados()
    {
        var servicio = new JwtTokenService(Settings);
        var antes = DateTime.UtcNow;

        var (token, expira) = servicio.GenerarToken(CrearUsuario(RolUsuario.Admin));
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);

        Assert.Equal(Settings.Issuer, jwt.Issuer);
        Assert.Contains(Settings.Audience, jwt.Audiences);
        Assert.InRange(expira, antes.AddMinutes(59), DateTime.UtcNow.AddMinutes(61));
        Assert.Equal(expira, jwt.ValidTo, TimeSpan.FromSeconds(1));
    }

    [Fact]
    public void GenerarToken_EsValidoConLaConfiguracionYConservaElRol()
    {
        var servicio = new JwtTokenService(Settings);
        var usuario = CrearUsuario(RolUsuario.Admin);

        var (token, _) = servicio.GenerarToken(usuario);

        var parametros = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = Settings.Issuer,
            ValidAudience = Settings.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Settings.Key)),
            NameClaimType = JwtRegisteredClaimNames.Name,
            RoleClaimType = "role",
            ClockSkew = TimeSpan.Zero
        };

        var handler = new JwtSecurityTokenHandler { MapInboundClaims = false };
        var principal = handler.ValidateToken(token, parametros, out _);

        Assert.True(principal.IsInRole("Admin"));
        Assert.Equal("7", principal.FindFirst(JwtRegisteredClaimNames.Sub)?.Value);
        Assert.Equal("Vendedor Uno", principal.Identity?.Name);
    }
}
