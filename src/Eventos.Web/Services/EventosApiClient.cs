using System.Globalization;
using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;
using Eventos.Application.DTOs;
using Microsoft.AspNetCore.WebUtilities;

namespace Eventos.Web.Services;

public class EventosApiClient
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly HttpClient _httpClient;

    public EventosApiClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<(LoginResponse? Sesion, string? MensajeError)> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        HttpResponseMessage respuesta;

        try
        {
            respuesta = await _httpClient.PostAsJsonAsync("api/auth/login", request, JsonOptions, cancellationToken);
        }
        catch (HttpRequestException)
        {
            return (null, "No se pudo conectar con la API. Verifica que el servidor esté en ejecución.");
        }
        catch (TaskCanceledException)
        {
            return (null, "La API tardó demasiado en responder. Intenta nuevamente.");
        }

        if (respuesta.IsSuccessStatusCode)
        {
            var sesion = await respuesta.Content.ReadFromJsonAsync<LoginResponse>(JsonOptions, cancellationToken);
            return (sesion, sesion is null ? "La API devolvió una respuesta vacía." : null);
        }

        return (null, await LeerMensajeErrorAsync(respuesta, cancellationToken));
    }

    public async Task<(VentaDto? Venta, string? MensajeError)> RegistrarVentaAsync(CrearVentaRequest request, CancellationToken cancellationToken = default)
    {
        HttpResponseMessage respuesta;

        try
        {
            respuesta = await _httpClient.PostAsJsonAsync("api/ventas", request, JsonOptions, cancellationToken);
        }
        catch (HttpRequestException)
        {
            return (null, "No se pudo conectar con la API. Verifica que el servidor esté en ejecución.");
        }
        catch (TaskCanceledException)
        {
            return (null, "La API tardó demasiado en responder. Intenta nuevamente.");
        }

        if (respuesta.IsSuccessStatusCode)
        {
            var venta = await respuesta.Content.ReadFromJsonAsync<VentaDto>(JsonOptions, cancellationToken);
            return venta is null
                ? (null, "La API devolvió una respuesta vacía.")
                : (venta, null);
        }

        if (respuesta.StatusCode == HttpStatusCode.Unauthorized)
            return (null, "Tu sesión expiró. Cierra sesión e inicia nuevamente.");

        return (null, await LeerMensajeErrorAsync(respuesta, cancellationToken));
    }

    public async Task<(ResultadoPaginadoDto<EventoDto>? Resultado, string? MensajeError)> ObtenerEventosAsync(
        FiltroEventosRequest filtro, CancellationToken cancellationToken = default)
    {
        HttpResponseMessage respuesta;

        try
        {
            var parametros = new Dictionary<string, string?>
            {
                ["soloVendibles"] = filtro.SoloVendibles ? "true" : "false",
                ["pagina"] = filtro.Pagina.ToString(CultureInfo.InvariantCulture),
                ["tamanoPagina"] = filtro.TamanoPagina.ToString(CultureInfo.InvariantCulture)
            };

            if (!string.IsNullOrWhiteSpace(filtro.Nombre))
                parametros["nombre"] = filtro.Nombre.Trim();

            if (filtro.FechaDesde.HasValue)
                parametros["fechaDesde"] = filtro.FechaDesde.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

            if (filtro.FechaHasta.HasValue)
                parametros["fechaHasta"] = filtro.FechaHasta.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

            var url = QueryHelpers.AddQueryString("api/eventos", parametros);
            respuesta = await _httpClient.GetAsync(url, cancellationToken);
        }
        catch (HttpRequestException)
        {
            return (null, "No se pudo conectar con la API. Verifica que el servidor esté en ejecución.");
        }
        catch (TaskCanceledException)
        {
            return (null, "La API tardó demasiado en responder. Intenta nuevamente.");
        }

        if (respuesta.IsSuccessStatusCode)
        {
            var resultado = await respuesta.Content.ReadFromJsonAsync<ResultadoPaginadoDto<EventoDto>>(JsonOptions, cancellationToken);
            return resultado is null
                ? (null, "La API devolvió una respuesta vacía.")
                : (resultado, null);
        }

        if (respuesta.StatusCode == HttpStatusCode.Unauthorized)
            return (null, "Tu sesión expiró. Cierra sesión e inicia nuevamente.");

        return (null, await LeerMensajeErrorAsync(respuesta, cancellationToken));
    }

    public async Task<(EventoDto? Evento, string? MensajeError)> ObtenerEventoAsync(int id, CancellationToken cancellationToken = default)
    {
        HttpResponseMessage respuesta;

        try
        {
            respuesta = await _httpClient.GetAsync($"api/eventos/{id}", cancellationToken);
        }
        catch (HttpRequestException)
        {
            return (null, "No se pudo conectar con la API. Verifica que el servidor esté en ejecución.");
        }
        catch (TaskCanceledException)
        {
            return (null, "La API tardó demasiado en responder. Intenta nuevamente.");
        }

        if (respuesta.IsSuccessStatusCode)
        {
            var evento = await respuesta.Content.ReadFromJsonAsync<EventoDto>(JsonOptions, cancellationToken);
            return evento is null
                ? (null, "La API devolvió una respuesta vacía.")
                : (evento, null);
        }

        if (respuesta.StatusCode == HttpStatusCode.Unauthorized)
            return (null, "Tu sesión expiró. Cierra sesión e inicia nuevamente.");

        return (null, await LeerMensajeErrorAsync(respuesta, cancellationToken));
    }

    public async Task<(EventoDto? Evento, string? MensajeError)> CrearEventoAsync(CrearEventoRequest request, CancellationToken cancellationToken = default)
    {
        HttpResponseMessage respuesta;

        try
        {
            respuesta = await _httpClient.PostAsJsonAsync("api/eventos", request, JsonOptions, cancellationToken);
        }
        catch (HttpRequestException)
        {
            return (null, "No se pudo conectar con la API. Verifica que el servidor esté en ejecución.");
        }
        catch (TaskCanceledException)
        {
            return (null, "La API tardó demasiado en responder. Intenta nuevamente.");
        }

        if (respuesta.IsSuccessStatusCode)
        {
            var evento = await respuesta.Content.ReadFromJsonAsync<EventoDto>(JsonOptions, cancellationToken);
            return evento is null
                ? (null, "La API devolvió una respuesta vacía.")
                : (evento, null);
        }

        if (respuesta.StatusCode == HttpStatusCode.Unauthorized)
            return (null, "Tu sesión expiró. Cierra sesión e inicia nuevamente.");

        if (respuesta.StatusCode == HttpStatusCode.Forbidden)
            return (null, "Solo un administrador puede gestionar eventos.");

        return (null, await LeerMensajeErrorAsync(respuesta, cancellationToken));
    }

    public async Task<(EventoDto? Evento, string? MensajeError)> ActualizarEventoAsync(int id, ActualizarEventoRequest request, CancellationToken cancellationToken = default)
    {
        HttpResponseMessage respuesta;

        try
        {
            respuesta = await _httpClient.PutAsJsonAsync($"api/eventos/{id}", request, JsonOptions, cancellationToken);
        }
        catch (HttpRequestException)
        {
            return (null, "No se pudo conectar con la API. Verifica que el servidor esté en ejecución.");
        }
        catch (TaskCanceledException)
        {
            return (null, "La API tardó demasiado en responder. Intenta nuevamente.");
        }

        if (respuesta.IsSuccessStatusCode)
        {
            var evento = await respuesta.Content.ReadFromJsonAsync<EventoDto>(JsonOptions, cancellationToken);
            return evento is null
                ? (null, "La API devolvió una respuesta vacía.")
                : (evento, null);
        }

        if (respuesta.StatusCode == HttpStatusCode.Unauthorized)
            return (null, "Tu sesión expiró. Cierra sesión e inicia nuevamente.");

        if (respuesta.StatusCode == HttpStatusCode.Forbidden)
            return (null, "Solo un administrador puede gestionar eventos.");

        return (null, await LeerMensajeErrorAsync(respuesta, cancellationToken));
    }

    public async Task<(bool Exito, string? MensajeError)> DesactivarEventoAsync(int id, CancellationToken cancellationToken = default)
    {
        HttpResponseMessage respuesta;

        try
        {
            respuesta = await _httpClient.DeleteAsync($"api/eventos/{id}", cancellationToken);
        }
        catch (HttpRequestException)
        {
            return (false, "No se pudo conectar con la API. Verifica que el servidor esté en ejecución.");
        }
        catch (TaskCanceledException)
        {
            return (false, "La API tardó demasiado en responder. Intenta nuevamente.");
        }

        if (respuesta.IsSuccessStatusCode)
            return (true, null);

        if (respuesta.StatusCode == HttpStatusCode.Unauthorized)
            return (false, "Tu sesión expiró. Cierra sesión e inicia nuevamente.");

        if (respuesta.StatusCode == HttpStatusCode.Forbidden)
            return (false, "Solo un administrador puede gestionar eventos.");

        return (false, await LeerMensajeErrorAsync(respuesta, cancellationToken));
    }

    public async Task<(List<VentaDto>? Ventas, string? MensajeError)> ObtenerVentasAsync(CancellationToken cancellationToken = default)
    {
        HttpResponseMessage respuesta;

        try
        {
            respuesta = await _httpClient.GetAsync("api/ventas", cancellationToken);
        }
        catch (HttpRequestException)
        {
            return (null, "No se pudo conectar con la API. Verifica que el servidor esté en ejecución.");
        }
        catch (TaskCanceledException)
        {
            return (null, "La API tardó demasiado en responder. Intenta nuevamente.");
        }

        if (respuesta.IsSuccessStatusCode)
        {
            var ventas = await respuesta.Content.ReadFromJsonAsync<List<VentaDto>>(JsonOptions, cancellationToken);
            return (ventas ?? new List<VentaDto>(), null);
        }

        if (respuesta.StatusCode == HttpStatusCode.Unauthorized)
            return (null, "Tu sesión expiró. Cierra sesión e inicia nuevamente.");

        return (null, await LeerMensajeErrorAsync(respuesta, cancellationToken));
    }

    public async Task<(VentaDto? Venta, string? MensajeError)> AnularVentaAsync(int ventaId, CancellationToken cancellationToken = default)
    {
        HttpResponseMessage respuesta;

        try
        {
            respuesta = await _httpClient.PostAsync($"api/ventas/{ventaId}/anular", content: null, cancellationToken);
        }
        catch (HttpRequestException)
        {
            return (null, "No se pudo conectar con la API. Verifica que el servidor esté en ejecución.");
        }
        catch (TaskCanceledException)
        {
            return (null, "La API tardó demasiado en responder. Intenta nuevamente.");
        }

        if (respuesta.IsSuccessStatusCode)
        {
            var venta = await respuesta.Content.ReadFromJsonAsync<VentaDto>(JsonOptions, cancellationToken);
            return venta is null
                ? (null, "La API devolvió una respuesta vacía.")
                : (venta, null);
        }

        if (respuesta.StatusCode == HttpStatusCode.Unauthorized)
            return (null, "Tu sesión expiró. Cierra sesión e inicia nuevamente.");

        if (respuesta.StatusCode == HttpStatusCode.Forbidden)
            return (null, "Solo un administrador puede anular ventas.");

        return (null, await LeerMensajeErrorAsync(respuesta, cancellationToken));
    }

    private static async Task<string> LeerMensajeErrorAsync(HttpResponseMessage respuesta, CancellationToken cancellationToken)
    {
        try
        {
            var contenido = await respuesta.Content.ReadAsStringAsync(cancellationToken);
            if (!string.IsNullOrWhiteSpace(contenido))
            {
                using var documento = JsonDocument.Parse(contenido);
                var raiz = documento.RootElement;

                if (raiz.TryGetProperty("detail", out var detalle) &&
                    detalle.GetString() is { Length: > 0 } mensaje)
                {
                    return mensaje;
                }

                if (raiz.TryGetProperty("title", out var titulo) &&
                    titulo.GetString() is { Length: > 0 } encabezado)
                {
                    return encabezado;
                }
            }
        }
        catch (JsonException)
        {
        }

        return "Ocurrió un error al comunicarse con la API.";
    }
}
