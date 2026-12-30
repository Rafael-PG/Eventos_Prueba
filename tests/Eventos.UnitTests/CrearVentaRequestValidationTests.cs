using System.ComponentModel.DataAnnotations;
using Eventos.Application.DTOs;

namespace Eventos.UnitTests;

public class CrearVentaRequestValidationTests
{
    private static List<ValidationResult> Validar(CrearVentaRequest request)
    {
        var resultados = new List<ValidationResult>();
        Validator.TryValidateObject(request, new ValidationContext(request), resultados, validateAllProperties: true);
        return resultados;
    }

    [Fact]
    public void DatosValidos_NoGeneranErroresDeValidacion()
    {
        var errores = Validar(new CrearVentaRequest { EventoId = 1, Cantidad = 2 });

        Assert.Empty(errores);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void CantidadNoPositiva_EsRechazada(int cantidad)
    {
        var errores = Validar(new CrearVentaRequest { EventoId = 1, Cantidad = cantidad });

        Assert.Contains(errores, e => e.MemberNames.Contains(nameof(CrearVentaRequest.Cantidad)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void EventoIdNoValido_EsRechazado(int eventoId)
    {
        var errores = Validar(new CrearVentaRequest { EventoId = eventoId, Cantidad = 1 });

        Assert.Contains(errores, e => e.MemberNames.Contains(nameof(CrearVentaRequest.EventoId)));
    }
}
