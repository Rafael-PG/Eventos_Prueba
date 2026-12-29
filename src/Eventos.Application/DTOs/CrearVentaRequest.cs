using System.ComponentModel.DataAnnotations;

namespace Eventos.Application.DTOs;

// Solo se reciben el evento y la cantidad.
// El vendedor sale del token y el importe lo calcula el servidor.
public class CrearVentaRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Debe indicar un evento válido.")]
    public int EventoId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "La cantidad de entradas debe ser mayor a cero.")]
    public int Cantidad { get; set; }
}
