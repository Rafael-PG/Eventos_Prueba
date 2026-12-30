using Eventos.Application.Common;

namespace Eventos.UnitTests;

public class ResultadoTests
{
    [Fact]
    public void Ok_SetiaBanderaCodigoMensajeYValor()
    {
        var resultado = Resultado<int>.Ok(42, "Venta registrada.");

        Assert.True(resultado.Exitoso);
        Assert.Equal(CodigosResultado.Ok, resultado.Codigo);
        Assert.Equal("Venta registrada.", resultado.Mensaje);
        Assert.Equal(42, resultado.Valor);
    }

    [Fact]
    public void Error_SetiaBanderaCodigoYMensajeSinValor()
    {
        var resultado = Resultado<int>.Error(CodigosResultado.SinCupo, "No hay cupo.");

        Assert.False(resultado.Exitoso);
        Assert.Equal(CodigosResultado.SinCupo, resultado.Codigo);
        Assert.Equal("No hay cupo.", resultado.Mensaje);
        Assert.Equal(0, resultado.Valor);
    }

    [Fact]
    public void Ok_SinMensaje_UsaMensajeVacioYValorPorDefecto()
    {
        var resultado = Resultado<string>.Ok("dato");

        Assert.True(resultado.Exitoso);
        Assert.Equal(string.Empty, resultado.Mensaje);
        Assert.Equal("dato", resultado.Valor);
    }
}
