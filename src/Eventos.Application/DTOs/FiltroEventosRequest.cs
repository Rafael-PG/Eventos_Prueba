using System.ComponentModel.DataAnnotations;

namespace Eventos.Application.DTOs;

public class FiltroEventosRequest
{
    public string? Nombre { get; set; }

    public DateOnly? FechaDesde { get; set; }

    public DateOnly? FechaHasta { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "La página debe ser mayor o igual a 1.")]
    public int Pagina { get; set; } = 1;

    [Range(1, 50, ErrorMessage = "El tamaño de página debe estar entre 1 y 50.")]
    public int TamanoPagina { get; set; } = 10;

    public bool SoloVendibles { get; set; }
}
