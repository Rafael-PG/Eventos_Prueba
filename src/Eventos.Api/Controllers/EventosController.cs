using Eventos.Application.Common;
using Eventos.Application.DTOs;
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
    public async Task<IActionResult> Listar([FromQuery] FiltroEventosRequest filtro, CancellationToken cancellationToken = default)
    {
        var resultado = await _eventoService.ListarAsync(filtro, cancellationToken);

        if (!resultado.Exitoso)
            return MapearError(resultado.Codigo, resultado.Mensaje);

        return Ok(resultado.Valor);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> ObtenerPorId(int id, CancellationToken cancellationToken)
    {
        var evento = await _eventoService.ObtenerPorIdAsync(id, cancellationToken);

        if (evento is null)
        {
            return Problema(StatusCodes.Status404NotFound, CodigosResultado.EventoNoEncontrado,
                "Evento no encontrado", "No existe un evento con el id indicado.");
        }

        return Ok(evento);
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Crear([FromBody] CrearEventoRequest request, CancellationToken cancellationToken)
    {
        var resultado = await _eventoService.CrearAsync(request, cancellationToken);

        if (!resultado.Exitoso)
            return MapearError(resultado.Codigo, resultado.Mensaje);

        return CreatedAtAction(nameof(ObtenerPorId), new { id = resultado.Valor!.Id }, resultado.Valor);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Actualizar(int id, [FromBody] ActualizarEventoRequest request, CancellationToken cancellationToken)
    {
        var resultado = await _eventoService.ActualizarAsync(id, request, cancellationToken);

        if (!resultado.Exitoso)
            return MapearError(resultado.Codigo, resultado.Mensaje);

        return Ok(resultado.Valor);
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Desactivar(int id, CancellationToken cancellationToken)
    {
        var resultado = await _eventoService.DesactivarAsync(id, cancellationToken);

        if (!resultado.Exitoso)
            return MapearError(resultado.Codigo, resultado.Mensaje);

        return NoContent();
    }

    private ObjectResult MapearError(string codigo, string mensaje)
    {
        return codigo switch
        {
            CodigosResultado.DatosInvalidos => Problema(StatusCodes.Status400BadRequest, codigo, "Datos inválidos", mensaje),
            CodigosResultado.EventoNoEncontrado => Problema(StatusCodes.Status404NotFound, codigo, "Evento no encontrado", mensaje),
            CodigosResultado.CapacidadMenorAVendidas => Problema(StatusCodes.Status409Conflict, codigo, "Capacidad insuficiente", mensaje),
            _ => Problema(StatusCodes.Status400BadRequest, codigo, "No se pudo completar la operación", mensaje)
        };
    }
}
