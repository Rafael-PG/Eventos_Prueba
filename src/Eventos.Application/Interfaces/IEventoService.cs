using Eventos.Application.Common;
using Eventos.Application.DTOs;

namespace Eventos.Application.Interfaces;

public interface IEventoService
{
    Task<Resultado<ResultadoPaginadoDto<EventoDto>>> ListarAsync(FiltroEventosRequest filtro, CancellationToken cancellationToken = default);
    Task<EventoDto?> ObtenerPorIdAsync(int id, CancellationToken cancellationToken = default);
    Task<Resultado<EventoDto>> CrearAsync(CrearEventoRequest request, CancellationToken cancellationToken = default);
    Task<Resultado<EventoDto>> ActualizarAsync(int id, ActualizarEventoRequest request, CancellationToken cancellationToken = default);
    Task<Resultado<EventoDto>> DesactivarAsync(int id, CancellationToken cancellationToken = default);
}
