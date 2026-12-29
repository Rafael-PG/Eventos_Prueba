using Eventos.Domain.Enums;

namespace Eventos.Domain.Entities;

public class Evento
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public DateTime FechaCelebracion { get; set; }
    public decimal PrecioEntrada { get; set; }
    public int CapacidadTotal { get; set; }
    public EstadoEvento Estado { get; set; } = EstadoEvento.Activo;

    public ICollection<Venta> Ventas { get; set; } = new List<Venta>();
}
