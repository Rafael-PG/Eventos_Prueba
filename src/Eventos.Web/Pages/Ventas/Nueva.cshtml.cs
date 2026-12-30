using Eventos.Application.DTOs;
using Eventos.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Eventos.Web.Pages.Ventas;

[Authorize(Roles = "Vendedor")]
public class NuevaModel : PageModel
{
    private readonly EventosApiClient _apiClient;

    public NuevaModel(EventosApiClient apiClient)
    {
        _apiClient = apiClient;
    }

    [BindProperty]
    public CrearVentaRequest Entrada { get; set; } = new();

    public List<EventoDto> Eventos { get; private set; } = [];
    public string? MensajeError { get; private set; }

    public async Task OnGetAsync(int? eventoId, CancellationToken cancellationToken)
    {
        await CargarEventosAsync(cancellationToken);

        if (eventoId.HasValue && Eventos.Any(e => e.Id == eventoId.Value))
            Entrada.EventoId = eventoId.Value;
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            await CargarEventosAsync(cancellationToken);
            return Page();
        }

        var (venta, mensajeError) = await _apiClient.RegistrarVentaAsync(Entrada, cancellationToken);

        if (venta is null)
        {
            MensajeError = mensajeError ?? "No se pudo registrar la venta.";
            await CargarEventosAsync(cancellationToken);
            return Page();
        }

        TempData["VentaExitosa"] =
            $"Venta #{venta.Id} registrada: {venta.Cantidad} entrada(s) para \"{venta.EventoNombre}\". Importe total: {venta.ImporteTotal:0.00}.";

        return RedirectToPage("/Ventas/Nueva", new { eventoId = Entrada.EventoId });
    }

    private async Task CargarEventosAsync(CancellationToken cancellationToken)
    {
        var (eventos, mensajeError) = await _apiClient.ObtenerEventosAsync(soloVendibles: true, cancellationToken);

        Eventos = eventos ?? [];

        if (mensajeError is not null)
            MensajeError = mensajeError;
    }
}
