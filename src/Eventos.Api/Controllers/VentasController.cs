using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Eventos.Application.Common;
using Eventos.Application.DTOs;
using Eventos.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Eventos.Api.Controllers;

[Route("api/ventas")]
[Authorize]
public class VentasController : ApiControllerBase
{
    private readonly IVentaService _ventaService;

    public VentasController(IVentaService ventaService)
    {
        _ventaService = ventaService;
    }

    [HttpPost]
    [Authorize(Roles = "Vendedor")]
    public async Task<IActionResult> Registrar([FromBody] CrearVentaRequest request, CancellationToken cancellationToken)
    {
        var vendedorId = int.Parse(User.FindFirstValue(JwtRegisteredClaimNames.Sub)!);

        var resultado = await _ventaService.RegistrarAsync(request, vendedorId, cancellationToken);

        if (!resultado.Exitoso)
            return MapearError(resultado.Codigo, resultado.Mensaje);

        return Created($"/api/ventas/{resultado.Valor!.Id}", resultado.Valor);
    }

    private ObjectResult MapearError(string codigo, string mensaje)
    {
        return codigo switch
        {
            CodigosResultado.DatosInvalidos => Problema(StatusCodes.Status400BadRequest, codigo, "Datos inválidos", mensaje),
            CodigosResultado.EventoNoEncontrado => Problema(StatusCodes.Status404NotFound, codigo, "Evento no encontrado", mensaje),
            CodigosResultado.EventoInactivo => Problema(StatusCodes.Status409Conflict, codigo, "Evento inactivo", mensaje),
            CodigosResultado.EventoFinalizado => Problema(StatusCodes.Status409Conflict, codigo, "Evento finalizado", mensaje),
            CodigosResultado.SinCupo => Problema(StatusCodes.Status409Conflict, codigo, "Sin cupo disponible", mensaje),
            CodigosResultado.VentaNoEncontrada => Problema(StatusCodes.Status404NotFound, codigo, "Venta no encontrada", mensaje),
            CodigosResultado.VentaYaAnulada => Problema(StatusCodes.Status409Conflict, codigo, "Venta ya anulada", mensaje),
            _ => Problema(StatusCodes.Status400BadRequest, codigo, "No se pudo completar la operación", mensaje)
        };
    }
}
