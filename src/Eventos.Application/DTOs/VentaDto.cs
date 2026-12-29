using Eventos.Domain.Enums;

namespace Eventos.Application.DTOs;

public class VentaDto
{
    public int Id { get; set; }
    public int EventoId { get; set; }
    public string EventoNombre { get; set; } = string.Empty;
    public int VendedorId { get; set; }
    public string VendedorNombre { get; set; } = string.Empty;
    public int Cantidad { get; set; }
    public decimal ImporteTotal { get; set; }
    public DateTime FechaVenta { get; set; }
    public EstadoVenta Estado { get; set; }
    public DateTime? FechaAnulacion { get; set; }
}
