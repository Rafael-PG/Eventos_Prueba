using Eventos.Domain.Enums;

namespace Eventos.Application.DTOs;

public class EventoDto
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public DateTime FechaCelebracion { get; set; }
    public decimal PrecioEntrada { get; set; }
    public int CapacidadTotal { get; set; }
    public int EntradasVendidas { get; set; }
    public int EntradasDisponibles { get; set; }
    public EstadoEvento Estado { get; set; }
}
