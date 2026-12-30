using System.ComponentModel.DataAnnotations;

namespace Eventos.Application.DTOs;

public class ActualizarEventoRequest
{
    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(150, ErrorMessage = "El nombre no puede superar los 150 caracteres.")]
    public string Nombre { get; set; } = string.Empty;

    [Required(ErrorMessage = "La fecha de celebración es obligatoria.")]
    public DateTime? FechaCelebracion { get; set; }

    [Range(typeof(decimal), "0.01", "9999999999999999.99", ErrorMessage = "El precio de la entrada debe ser mayor a cero.")]
    public decimal PrecioEntrada { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "La capacidad total debe ser mayor a cero.")]
    public int CapacidadTotal { get; set; }
}
