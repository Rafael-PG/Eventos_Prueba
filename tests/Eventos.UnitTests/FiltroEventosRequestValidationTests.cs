using System.ComponentModel.DataAnnotations;
using Eventos.Application.DTOs;

namespace Eventos.UnitTests;

public class FiltroEventosRequestValidationTests
{
    private static List<ValidationResult> Validar(FiltroEventosRequest filtro)
    {
        var resultados = new List<ValidationResult>();
        Validator.TryValidateObject(filtro, new ValidationContext(filtro), resultados, validateAllProperties: true);
        return resultados;
    }

    [Fact]
    public void ValoresPorDefecto_NoGeneranErroresDeValidacion()
    {
        var errores = Validar(new FiltroEventosRequest());

        Assert.Empty(errores);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void PaginaNoPositiva_EsRechazada(int pagina)
    {
        var filtro = new FiltroEventosRequest { Pagina = pagina };

        var errores = Validar(filtro);

        Assert.Contains(errores, e => e.MemberNames.Contains(nameof(FiltroEventosRequest.Pagina)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(51)]
    public void TamanoPaginaFueraDeRango_EsRechazado(int tamanoPagina)
    {
        var filtro = new FiltroEventosRequest { TamanoPagina = tamanoPagina };

        var errores = Validar(filtro);

        Assert.Contains(errores, e => e.MemberNames.Contains(nameof(FiltroEventosRequest.TamanoPagina)));
    }
}
