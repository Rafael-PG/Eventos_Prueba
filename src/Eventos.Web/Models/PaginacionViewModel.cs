using Eventos.Application.DTOs;

namespace Eventos.Web.Models;

public class PaginacionViewModel
{
    public FiltroEventosRequest Filtro { get; set; } = new();
    public ResultadoPaginadoDto<EventoDto> Resultado { get; set; } = new();
}
