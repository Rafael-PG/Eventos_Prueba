using Eventos.Application.DTOs;
using Eventos.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Eventos.Web.Pages.Ventas;

[Authorize(Roles = "Admin,Vendedor")]
public class IndexModel : PageModel
{
    private readonly EventosApiClient _apiClient;

    public IndexModel(EventosApiClient apiClient)
    {
        _apiClient = apiClient;
    }

    public List<VentaDto> Ventas { get; private set; } = [];
    public string? MensajeError { get; private set; }
    public bool EsAdmin { get; private set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        EsAdmin = User.IsInRole("Admin");
        await CargarVentasAsync(cancellationToken);
    }

    public async Task<IActionResult> OnPostAnularAsync(int ventaId, CancellationToken cancellationToken)
    {
        if (!User.IsInRole("Admin"))
            return Forbid();

        var (venta, mensajeError) = await _apiClient.AnularVentaAsync(ventaId, cancellationToken);

        if (venta is null)
        {
            TempData["MensajeError"] = mensajeError ?? "No se pudo anular la venta.";
        }
        else
        {
            TempData["MensajeExito"] =
                $"Venta #{venta.Id} anulada correctamente. Las {venta.Cantidad} entrada(s) volvieron al cupo de \"{venta.EventoNombre}\".";
        }

        return RedirectToPage("/Ventas/Index");
    }

    private async Task CargarVentasAsync(CancellationToken cancellationToken)
    {
        var (ventas, mensajeError) = await _apiClient.ObtenerVentasAsync(cancellationToken);

        Ventas = ventas ?? [];

        if (mensajeError is not null)
            MensajeError = mensajeError;
    }
}
