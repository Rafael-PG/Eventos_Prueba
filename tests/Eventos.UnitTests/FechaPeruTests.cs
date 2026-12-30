using Eventos.Application.Common;

namespace Eventos.UnitTests;

public class FechaPeruTests
{
    [Fact]
    public void DesdeUtc_ConvierteFechaSinZonaAHoraPeru()
    {
        var utc = new DateTime(2026, 12, 30, 3, 54, 0);

        var peru = FechaPeru.DesdeUtc(utc);

        Assert.Equal(new DateTime(2026, 12, 29, 22, 54, 0), peru);
    }

    [Fact]
    public void Ahora_EstaCincoHorasAtrasDeUtc()
    {
        var diferencia = DateTime.UtcNow - FechaPeru.Ahora;

        Assert.InRange(
            diferencia,
            TimeSpan.FromHours(5) - TimeSpan.FromSeconds(1),
            TimeSpan.FromHours(5) + TimeSpan.FromSeconds(1));
    }
}
