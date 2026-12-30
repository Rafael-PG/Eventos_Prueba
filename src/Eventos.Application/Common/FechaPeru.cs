namespace Eventos.Application.Common;

public static class FechaPeru
{
    private static readonly TimeZoneInfo Zona = TimeZoneInfo.FindSystemTimeZoneById(
        OperatingSystem.IsWindows() ? "SA Pacific Standard Time" : "America/Lima");

    public static DateTime Ahora => TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, Zona);

    public static DateTime DesdeUtc(DateTime fecha)
    {
        var utc = DateTime.SpecifyKind(fecha, DateTimeKind.Utc);
        return TimeZoneInfo.ConvertTimeFromUtc(utc, Zona);
    }
}
