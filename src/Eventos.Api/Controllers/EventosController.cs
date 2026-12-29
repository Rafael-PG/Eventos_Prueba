using Eventos.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Eventos.Api.Controllers;

[Route("api/eventos")]
[Authorize(Roles = "Admin,Vendedor")]
public class EventosController : ApiControllerBase
{
    private readonly IEventoService _eventoService;

    public EventosController(IEventoService eventoService)
    {
        _eventoService = eventoService;
    }

    [HttpGet]
    public async Task<IActionResult> Listar([FromQuery] bool soloVendibles = false, CancellationToken cancellationToken = default)
    {
        var eventos = await _eventoService.ListarAsync(soloVendibles, cancellationToken);
        return Ok(eventos);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> ObtenerPorId(int id, CancellationToken cancellationToken)
    {
        var evento = await _eventoService.ObtenerPorIdAsync(id, cancellationToken);

        if (evento is null)
        {
            return Problema(StatusCodes.Status404NotFound, "EVENTO_NO_ENCONTRADO",
                "Evento no encontrado", "No existe un evento con el id indicado.");
        }

        return Ok(evento);
    }
}
