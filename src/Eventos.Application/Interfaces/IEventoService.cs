using Eventos.Application.DTOs;

namespace Eventos.Application.Interfaces;

public interface IEventoService
{
    Task<List<EventoDto>> ListarAsync(bool soloVendibles, CancellationToken cancellationToken = default);
    Task<EventoDto?> ObtenerPorIdAsync(int id, CancellationToken cancellationToken = default);
}
