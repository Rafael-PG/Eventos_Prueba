using Eventos.Application.DTOs;
using Eventos.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Eventos.Web.Pages;

[Authorize]
public class EventosModel : PageModel
{
    private readonly EventosApiClient _apiClient;

    public EventosModel(EventosApiClient apiClient)
    {
        _apiClient = apiClient;
    }

    public List<EventoDto> Eventos { get; private set; } = [];
    public string? MensajeError { get; private set; }
    public bool EsAdmin { get; private set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        EsAdmin = User.IsInRole("Admin");

        var (eventos, mensajeError) = await _apiClient.ObtenerEventosAsync(soloVendibles: !EsAdmin, cancellationToken);

        Eventos = eventos ?? [];
        MensajeError = mensajeError;
    }
}
