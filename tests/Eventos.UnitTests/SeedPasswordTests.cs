using Eventos.Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace Eventos.UnitTests;

public class SeedPasswordTests
{
    private const string HashAdmin = "AQAAAAIAAYagAAAAEBzV2GnQJz8uzolKCT9Zt0YiuZVqRA1p0dbPOMUDbZoRQ41vmvAXut+Pkyu2DMOQsg==";
    private const string HashVendedor = "AQAAAAIAAYagAAAAEMR9LPHTbR+2a4bmel42xGknWLHje9DvbGV2+i1FmUnTnIq9kPeKthE0VaS3nx8PAQ==";

    private readonly PasswordHasher<Usuario> _hasher = new();

    [Theory]
    [InlineData(HashAdmin, "Admin123.")]
    [InlineData(HashVendedor, "Vendedor123.")]
    public void HashDelSeed_CorrespondeALaContrasenaDocumentada(string hash, string contrasena)
    {
        var usuario = new Usuario { Email = "prueba@gmail.com", PasswordHash = hash };

        var resultado = _hasher.VerifyHashedPassword(usuario, hash, contrasena);

        Assert.NotEqual(PasswordVerificationResult.Failed, resultado);
    }

    [Theory]
    [InlineData(HashAdmin, "OtraClave123.")]
    [InlineData(HashVendedor, "Admin123.")]
    public void HashDelSeed_RechazaUnaContrasenaIncorrecta(string hash, string contrasena)
    {
        var usuario = new Usuario { Email = "prueba@gmail.com", PasswordHash = hash };

        var resultado = _hasher.VerifyHashedPassword(usuario, hash, contrasena);

        Assert.Equal(PasswordVerificationResult.Failed, resultado);
    }
}
