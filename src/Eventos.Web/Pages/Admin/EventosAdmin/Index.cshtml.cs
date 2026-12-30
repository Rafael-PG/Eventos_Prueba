using Eventos.Application.DTOs;
using Eventos.Web.Models;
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

    public FiltroEventosRequest Filtro { get; private set; } = new();
    public ResultadoPaginadoDto<EventoDto> Resultado { get; private set; } = new();
    public List<EventoDto> Eventos => Resultado.Items;
    public PaginacionViewModel Paginacion => new() { Filtro = Filtro, Resultado = Resultado };
    public string? MensajeError { get; private set; }
    public bool HayFiltros =>
        !string.IsNullOrWhiteSpace(Filtro.Nombre) || Filtro.FechaDesde.HasValue || Filtro.FechaHasta.HasValue;

    public async Task OnGetAsync(string? nombre, DateOnly? fechaDesde, DateOnly? fechaHasta, int pagina, CancellationToken cancellationToken)
    {
        Filtro = new FiltroEventosRequest
        {
            Nombre = nombre,
            FechaDesde = fechaDesde,
            FechaHasta = fechaHasta,
            Pagina = pagina > 0 ? pagina : 1,
            TamanoPagina = 10,
            SoloVendibles = false
        };

        var (resultado, mensajeError) = await _apiClient.ObtenerEventosAsync(Filtro, cancellationToken);

        Resultado = resultado ?? new ResultadoPaginadoDto<EventoDto>();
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
