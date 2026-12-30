using Eventos.Application.DTOs;
using Eventos.Web.Models;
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

    public FiltroEventosRequest Filtro { get; private set; } = new();
    public ResultadoPaginadoDto<EventoDto> Resultado { get; private set; } = new();
    public List<EventoDto> Eventos => Resultado.Items;
    public PaginacionViewModel Paginacion => new() { Filtro = Filtro, Resultado = Resultado };
    public string? MensajeError { get; private set; }
    public bool EsAdmin { get; private set; }
    public bool HayFiltros =>
        !string.IsNullOrWhiteSpace(Filtro.Nombre) || Filtro.FechaDesde.HasValue || Filtro.FechaHasta.HasValue;

    public async Task OnGetAsync(string? nombre, DateOnly? fechaDesde, DateOnly? fechaHasta, int pagina, CancellationToken cancellationToken)
    {
        EsAdmin = User.IsInRole("Admin");

        Filtro = new FiltroEventosRequest
        {
            Nombre = nombre,
            FechaDesde = fechaDesde,
            FechaHasta = fechaHasta,
            Pagina = pagina > 0 ? pagina : 1,
            TamanoPagina = 10,
            SoloVendibles = !EsAdmin
        };

        var (resultado, mensajeError) = await _apiClient.ObtenerEventosAsync(Filtro, cancellationToken);

        Resultado = resultado ?? new ResultadoPaginadoDto<EventoDto>();
        MensajeError = mensajeError;
    }
}
