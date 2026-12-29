using Eventos.Domain.Enums;

namespace Eventos.Domain.Entities;

public class Venta
{
    public int Id { get; set; }
    public int EventoId { get; set; }
    public int VendedorId { get; set; }
    public int Cantidad { get; set; }
    public decimal ImporteTotal { get; set; }
    public DateTime FechaVenta { get; set; }
    public EstadoVenta Estado { get; set; } = EstadoVenta.Confirmada;
    public DateTime? FechaAnulacion { get; set; }
    public int? AnuladaPorUsuarioId { get; set; }

    public Evento Evento { get; set; } = null!;
    public Usuario Vendedor { get; set; } = null!;
    public Usuario? AnuladaPorUsuario { get; set; }
}
