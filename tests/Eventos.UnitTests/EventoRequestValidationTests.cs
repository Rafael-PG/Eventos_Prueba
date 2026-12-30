using System.ComponentModel.DataAnnotations;
using Eventos.Application.Common;
using Eventos.Application.DTOs;

namespace Eventos.UnitTests;

public class EventoRequestValidationTests
{
    private static List<ValidationResult> Validar(CrearEventoRequest request)
    {
        var resultados = new List<ValidationResult>();
        Validator.TryValidateObject(request, new ValidationContext(request), resultados, validateAllProperties: true);
        return resultados;
    }

    private static CrearEventoRequest RequestValido() => new()
    {
        Nombre = "Concierto de prueba",
        FechaCelebracion = FechaPeru.Ahora.AddDays(30),
        PrecioEntrada = 50m,
        CapacidadTotal = 100
    };

    [Fact]
    public void DatosValidos_NoGeneranErroresDeValidacion()
    {
        var errores = Validar(RequestValido());

        Assert.Empty(errores);
    }

    [Fact]
    public void NombreVacio_EsRechazado()
    {
        var request = RequestValido();
        request.Nombre = "   ";

        var errores = Validar(request);

        Assert.Contains(errores, e => e.MemberNames.Contains(nameof(CrearEventoRequest.Nombre)));
    }

    [Fact]
    public void NombreMuyLargo_EsRechazado()
    {
        var request = RequestValido();
        request.Nombre = new string('A', 151);

        var errores = Validar(request);

        Assert.Contains(errores, e => e.MemberNames.Contains(nameof(CrearEventoRequest.Nombre)));
    }

    [Fact]
    public void FechaNula_EsRechazada()
    {
        var request = RequestValido();
        request.FechaCelebracion = null;

        var errores = Validar(request);

        Assert.Contains(errores, e => e.MemberNames.Contains(nameof(CrearEventoRequest.FechaCelebracion)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-10)]
    public void PrecioNoPositivo_EsRechazado(decimal precio)
    {
        var request = RequestValido();
        request.PrecioEntrada = precio;

        var errores = Validar(request);

        Assert.Contains(errores, e => e.MemberNames.Contains(nameof(CrearEventoRequest.PrecioEntrada)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void CapacidadNoPositiva_EsRechazada(int capacidad)
    {
        var request = RequestValido();
        request.CapacidadTotal = capacidad;

        var errores = Validar(request);

        Assert.Contains(errores, e => e.MemberNames.Contains(nameof(CrearEventoRequest.CapacidadTotal)));
    }

    [Fact]
    public void ActualizarEvento_RequestValido_NoGeneraErrores()
    {
        var request = new ActualizarEventoRequest
        {
            Nombre = "Evento actualizado",
            FechaCelebracion = FechaPeru.Ahora.AddDays(15),
            PrecioEntrada = 35.50m,
            CapacidadTotal = 50
        };

        var resultados = new List<ValidationResult>();
        Validator.TryValidateObject(request, new ValidationContext(request), resultados, validateAllProperties: true);

        Assert.Empty(resultados);
    }
}
