using Eventos.Application.DTOs;
using Eventos.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Eventos.Web.Pages.Admin.EventosAdmin;

[Authorize(Roles = "Admin")]
public class EditarModel : PageModel
{
    private readonly EventosApiClient _apiClient;

    public EditarModel(EventosApiClient apiClient)
    {
        _apiClient = apiClient;
    }

    [BindProperty]
    public int? EventoId { get; set; }

    [BindProperty]
    public CrearEventoRequest Entrada { get; set; } = new();

    public EventoDto? EventoActual { get; private set; }
    public string? MensajeError { get; private set; }
    public bool EsEdicion => EventoId.HasValue;

    public async Task<IActionResult> OnGetAsync(int? id, CancellationToken cancellationToken)
    {
        if (!id.HasValue)
            return Page();

        var (evento, mensajeError) = await _apiClient.ObtenerEventoAsync(id.Value, cancellationToken);

        if (evento is null)
        {
            TempData["MensajeError"] = mensajeError ?? "No se encontró el evento.";
            return RedirectToPage("/Admin/EventosAdmin/Index");
        }

        EventoId = evento.Id;
        EventoActual = evento;
        Entrada = new CrearEventoRequest
        {
            Nombre = evento.Nombre,
            FechaCelebracion = evento.FechaCelebracion,
            PrecioEntrada = evento.PrecioEntrada,
            CapacidadTotal = evento.CapacidadTotal
        };

        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return Page();

        if (EventoId.HasValue)
        {
            var request = new ActualizarEventoRequest
            {
                Nombre = Entrada.Nombre,
                FechaCelebracion = Entrada.FechaCelebracion,
                PrecioEntrada = Entrada.PrecioEntrada,
                CapacidadTotal = Entrada.CapacidadTotal
            };

            var (evento, mensajeError) = await _apiClient.ActualizarEventoAsync(EventoId.Value, request, cancellationToken);

            if (evento is null)
            {
                MensajeError = mensajeError ?? "No se pudo actualizar el evento.";
                return Page();
            }

            TempData["MensajeExito"] = $"Evento \"{evento.Nombre}\" actualizado correctamente.";
            return RedirectToPage("/Admin/EventosAdmin/Index");
        }

        var (creado, errorCrear) = await _apiClient.CrearEventoAsync(Entrada, cancellationToken);

        if (creado is null)
        {
            MensajeError = errorCrear ?? "No se pudo crear el evento.";
            return Page();
        }

        TempData["MensajeExito"] = $"Evento \"{creado.Nombre}\" creado correctamente.";
        return RedirectToPage("/Admin/EventosAdmin/Index");
    }
}
