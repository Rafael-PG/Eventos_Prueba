using Eventos.Application.DTOs;
using Eventos.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Eventos.Web.Pages.Admin.EventosAdmin;

[Authorize(Roles = "Admin")]
public class IndexModel : PageModel
{
    private readonly EventosApiClient _apiClient;

    public IndexModel(EventosApiClient apiClient)
    {
        _apiClient = apiClient;
    }

    public List<EventoDto> Eventos { get; private set; } = [];
    public string? MensajeError { get; private set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        var (eventos, mensajeError) = await _apiClient.ObtenerEventosAsync(soloVendibles: false, cancellationToken);

        Eventos = eventos ?? [];
        MensajeError = mensajeError;
    }

    public async Task<IActionResult> OnPostDesactivarAsync(int eventoId, CancellationToken cancellationToken)
    {
        if (!User.IsInRole("Admin"))
            return Forbid();

        var (exito, mensajeError) = await _apiClient.DesactivarEventoAsync(eventoId, cancellationToken);

        if (!exito)
            TempData["MensajeError"] = mensajeError ?? "No se pudo desactivar el evento.";
        else
            TempData["MensajeExito"] = "Evento desactivado correctamente.";

        return RedirectToPage("/Admin/EventosAdmin/Index");
    }
}
