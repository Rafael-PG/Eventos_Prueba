using Eventos.Application.Common;
using Eventos.Application.DTOs;

namespace Eventos.Application.Interfaces;

public interface IVentaService
{
    Task<Resultado<VentaDto>> RegistrarAsync(CrearVentaRequest request, int vendedorId, CancellationToken cancellationToken = default);
    Task<Resultado<VentaDto>> AnularAsync(int ventaId, int administradorId, CancellationToken cancellationToken = default);
    Task<List<VentaDto>> ListarAsync(int? vendedorId, CancellationToken cancellationToken = default);
    Task<VentaDto?> ObtenerPorIdAsync(int id, int? vendedorId, CancellationToken cancellationToken = default);
}
