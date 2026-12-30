using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Eventos.Application.Common;
using Eventos.Application.DTOs;
using Eventos.Domain.Enums;

namespace Eventos.IntegrationTests;

public class ApiIntegrationTests : IClassFixture<ApiFactory>
{
    private const string PasswordAdmin = "Admin123.";
    private const string PasswordVendedor = "Vendedor123.";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly ApiFactory _factory;

    public ApiIntegrationTests(ApiFactory factory)
    {
        _factory = factory;
        _factory.RestablecerBaseDatos();
    }

    [Fact]
    public async Task Login_ConCredencialesValidas_DevuelveTokenYUsuario()
    {
        var sesion = await IniciarSesionAsync("admin@gmail.com", PasswordAdmin);

        Assert.Equal(1, sesion.Usuario.Id);
        Assert.Equal("admin@gmail.com", sesion.Usuario.Email);
        Assert.Equal(RolUsuario.Admin, sesion.Usuario.Rol);
        Assert.True(sesion.ExpiraEnUtc > DateTime.UtcNow);

        using var cliente = CrearCliente(sesion.Token);
        var response = await cliente.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var usuario = await response.Content.ReadFromJsonAsync<UsuarioSesionDto>(JsonOptions);
        Assert.NotNull(usuario);
        Assert.Equal("Administrador", usuario!.Nombre);
        Assert.Equal(RolUsuario.Admin, usuario.Rol);
    }

    [Fact]
    public async Task Login_ConPasswordIncorrecta_Devuelve401()
    {
        using var cliente = _factory.CreateClient();
        var response = await cliente.PostAsJsonAsync("/api/auth/login",
            new LoginRequest { Email = "admin@gmail.com", Password = "Incorrecta123." }, JsonOptions);

        await VerificarProblemaAsync(response, HttpStatusCode.Unauthorized, "CREDENCIALES_INVALIDAS");
    }

    [Fact]
    public async Task RegistrarVenta_CalculaImporteYUsaElVendedorDelToken()
    {
        using var vendedor = await ClienteConRolAsync("vendedor@gmail.com", PasswordVendedor);

        var response = await vendedor.PostAsJsonAsync("/api/ventas",
            new { eventoId = 1, cantidad = 2, importeTotal = 1m, vendedorId = 1 }, JsonOptions);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var venta = await response.Content.ReadFromJsonAsync<VentaDto>(JsonOptions);
        Assert.NotNull(venta);
        Assert.EndsWith($"/api/ventas/{venta!.Id}", response.Headers.Location?.OriginalString);
        Assert.Equal(1, venta.EventoId);
        Assert.Equal(2, venta.VendedorId);
        Assert.Equal("Vendedor Uno", venta.VendedorNombre);
        Assert.Equal(2, venta.Cantidad);
        Assert.Equal(100.00m, venta.ImporteTotal);
        Assert.Equal(EstadoVenta.Confirmada, venta.Estado);

        var evento = await ObtenerEventoAsync(vendedor, 1);
        Assert.Equal(2, evento.EntradasVendidas);
        Assert.Equal(3, evento.EntradasDisponibles);

        var ventas = await vendedor.GetFromJsonAsync<List<VentaDto>>("/api/ventas", JsonOptions);
        Assert.NotNull(ventas);
        Assert.Single(ventas!);
        Assert.Equal(venta.Id, ventas![0].Id);
    }

    [Fact]
    public async Task RegistrarVenta_SinCupoSuficiente_Devuelve409()
    {
        using var vendedor = await ClienteConRolAsync("vendedor@gmail.com", PasswordVendedor);
        await RegistrarVentaAsync(vendedor, 1, 3);

        var response = await vendedor.PostAsJsonAsync("/api/ventas",
            new CrearVentaRequest { EventoId = 1, Cantidad = 3 }, JsonOptions);

        var problema = await VerificarProblemaAsync(response, HttpStatusCode.Conflict, "SIN_CUPO");
        Assert.Contains("Disponibles: 2", problema.GetProperty("detail").GetString());

        var evento = await ObtenerEventoAsync(vendedor, 1);
        Assert.Equal(3, evento.EntradasVendidas);
        Assert.Equal(2, evento.EntradasDisponibles);
    }

    [Fact]
    public async Task RegistrarVenta_EventoInexistenteInactivoOFinalizado_DevuelveError()
    {
        using var vendedor = await ClienteConRolAsync("vendedor@gmail.com", PasswordVendedor);

        var inexistente = await vendedor.PostAsJsonAsync("/api/ventas",
            new CrearVentaRequest { EventoId = 999, Cantidad = 1 }, JsonOptions);
        await VerificarProblemaAsync(inexistente, HttpStatusCode.NotFound, "EVENTO_NO_ENCONTRADO");

        var inactivo = await vendedor.PostAsJsonAsync("/api/ventas",
            new CrearVentaRequest { EventoId = 2, Cantidad = 1 }, JsonOptions);
        await VerificarProblemaAsync(inactivo, HttpStatusCode.Conflict, "EVENTO_INACTIVO");

        var finalizado = await vendedor.PostAsJsonAsync("/api/ventas",
            new CrearVentaRequest { EventoId = 3, Cantidad = 1 }, JsonOptions);
        await VerificarProblemaAsync(finalizado, HttpStatusCode.Conflict, "EVENTO_FINALIZADO");
    }

    [Fact]
    public async Task RegistrarVenta_EventoDentroDeLasProximasHoras_UsaHoraPeru()
    {
        using var admin = await ClienteConRolAsync("admin@gmail.com", PasswordAdmin);
        using var vendedor = await ClienteConRolAsync("vendedor@gmail.com", PasswordVendedor);
        var fecha = FechaPeru.Ahora.AddHours(2);

        var crear = await admin.PostAsJsonAsync("/api/eventos", new CrearEventoRequest
        {
            Nombre = "Evento dentro de dos horas",
            FechaCelebracion = fecha,
            PrecioEntrada = 25m,
            CapacidadTotal = 10
        }, JsonOptions);

        Assert.Equal(HttpStatusCode.Created, crear.StatusCode);
        var evento = await crear.Content.ReadFromJsonAsync<EventoDto>(JsonOptions);
        Assert.NotNull(evento);

        var venta = await RegistrarVentaAsync(vendedor, evento!.Id, 1);
        Assert.Equal(EstadoVenta.Confirmada, venta.Estado);
    }

    [Fact]
    public async Task AnularVenta_DevuelveCupoYSoloPermiteUnaAnulacion()
    {
        using var vendedor = await ClienteConRolAsync("vendedor@gmail.com", PasswordVendedor);
        using var admin = await ClienteConRolAsync("admin@gmail.com", PasswordAdmin);
        var venta = await RegistrarVentaAsync(vendedor, 1, 2);

        var response = await admin.PostAsync($"/api/ventas/{venta.Id}/anular", null);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var anulada = await response.Content.ReadFromJsonAsync<VentaDto>(JsonOptions);
        Assert.NotNull(anulada);
        Assert.Equal(EstadoVenta.Anulada, anulada!.Estado);
        Assert.NotNull(anulada.FechaAnulacion);

        var evento = await ObtenerEventoAsync(admin, 1);
        Assert.Equal(0, evento.EntradasVendidas);
        Assert.Equal(5, evento.EntradasDisponibles);

        var repetida = await admin.PostAsync($"/api/ventas/{venta.Id}/anular", null);
        await VerificarProblemaAsync(repetida, HttpStatusCode.Conflict, "VENTA_YA_ANULADA");

        var detalle = await vendedor.GetFromJsonAsync<VentaDto>($"/api/ventas/{venta.Id}", JsonOptions);
        Assert.NotNull(detalle);
        Assert.Equal(EstadoVenta.Anulada, detalle!.Estado);
    }

    [Fact]
    public async Task Vendedor_SoloVeSusVentasYNoPuedeConsultarVentasAjenas()
    {
        using var vendedor1 = await ClienteConRolAsync("vendedor@gmail.com", PasswordVendedor);
        using var vendedor2 = await ClienteConRolAsync("vendedor2@gmail.com", PasswordVendedor);
        using var admin = await ClienteConRolAsync("admin@gmail.com", PasswordAdmin);

        var venta1 = await RegistrarVentaAsync(vendedor1, 1, 1);
        var venta2 = await RegistrarVentaAsync(vendedor2, 1, 2);

        var ventas1 = await vendedor1.GetFromJsonAsync<List<VentaDto>>("/api/ventas", JsonOptions);
        var ventas2 = await vendedor2.GetFromJsonAsync<List<VentaDto>>("/api/ventas", JsonOptions);
        var ventasAdmin = await admin.GetFromJsonAsync<List<VentaDto>>("/api/ventas", JsonOptions);

        Assert.Single(ventas1!);
        Assert.Equal(venta1.Id, ventas1![0].Id);
        Assert.Equal(2, ventas1[0].VendedorId);

        Assert.Single(ventas2!);
        Assert.Equal(venta2.Id, ventas2![0].Id);
        Assert.Equal(3, ventas2[0].VendedorId);

        Assert.Equal(2, ventasAdmin!.Count);

        var ajena = await vendedor2.GetAsync($"/api/ventas/{venta1.Id}");
        await VerificarProblemaAsync(ajena, HttpStatusCode.NotFound, "VENTA_NO_ENCONTRADA");
    }

    [Fact]
    public async Task PermisosPorRol_RechazaAccionesNoPermitidas()
    {
        using var anonimo = _factory.CreateClient();
        var sinToken = await anonimo.GetAsync("/api/eventos");
        await VerificarProblemaAsync(sinToken, HttpStatusCode.Unauthorized, "NO_AUTENTICADO");

        using var vendedor = await ClienteConRolAsync("vendedor@gmail.com", PasswordVendedor);
        using var admin = await ClienteConRolAsync("admin@gmail.com", PasswordAdmin);
        var venta = await RegistrarVentaAsync(vendedor, 1, 1);

        var crearEvento = await vendedor.PostAsJsonAsync("/api/eventos", new CrearEventoRequest
        {
            Nombre = "Evento no permitido",
            FechaCelebracion = FechaPeru.Ahora.AddDays(10),
            PrecioEntrada = 10m,
            CapacidadTotal = 10
        }, JsonOptions);
        await VerificarProblemaAsync(crearEvento, HttpStatusCode.Forbidden, "SIN_PERMISO");

        var desactivar = await vendedor.DeleteAsync("/api/eventos/1");
        await VerificarProblemaAsync(desactivar, HttpStatusCode.Forbidden, "SIN_PERMISO");

        var anular = await vendedor.PostAsync($"/api/ventas/{venta.Id}/anular", null);
        await VerificarProblemaAsync(anular, HttpStatusCode.Forbidden, "SIN_PERMISO");

        var crearVentaAdmin = await admin.PostAsJsonAsync("/api/ventas",
            new CrearVentaRequest { EventoId = 1, Cantidad = 1 }, JsonOptions);
        await VerificarProblemaAsync(crearVentaAdmin, HttpStatusCode.Forbidden, "SIN_PERMISO");

        var ventaActual = await vendedor.GetFromJsonAsync<VentaDto>($"/api/ventas/{venta.Id}", JsonOptions);
        Assert.Equal(EstadoVenta.Confirmada, ventaActual!.Estado);
    }

    [Fact]
    public async Task Eventos_FiltrosYPaginacion()
    {
        using var admin = await ClienteConRolAsync("admin@gmail.com", PasswordAdmin);

        var pagina1 = await admin.GetFromJsonAsync<ResultadoPaginadoDto<EventoDto>>(
            "/api/eventos?pagina=1&tamanoPagina=2", JsonOptions);

        Assert.NotNull(pagina1);
        Assert.Equal(3, pagina1!.TotalRegistros);
        Assert.Equal(2, pagina1.TotalPaginas);
        Assert.Equal(new[] { 3, 1 }, pagina1.Items.Select(e => e.Id).ToArray());

        var pagina2 = await admin.GetFromJsonAsync<ResultadoPaginadoDto<EventoDto>>(
            "/api/eventos?pagina=2&tamanoPagina=2", JsonOptions);
        Assert.Single(pagina2!.Items);
        Assert.Equal(2, pagina2.Items[0].Id);

        var fueraDeRango = await admin.GetFromJsonAsync<ResultadoPaginadoDto<EventoDto>>(
            "/api/eventos?pagina=3&tamanoPagina=2", JsonOptions);
        Assert.Empty(fueraDeRango!.Items);
        Assert.Equal(3, fueraDeRango.TotalRegistros);
        Assert.Equal(2, fueraDeRango.TotalPaginas);

        var porNombre = await admin.GetFromJsonAsync<ResultadoPaginadoDto<EventoDto>>(
            "/api/eventos?nombre=Guns", JsonOptions);
        Assert.Single(porNombre!.Items);
        Assert.Equal("Concierto de Guns N' Roses", porNombre.Items[0].Nombre);

        var soloVendibles = await admin.GetFromJsonAsync<ResultadoPaginadoDto<EventoDto>>(
            "/api/eventos?soloVendibles=true", JsonOptions);
        Assert.Single(soloVendibles!.Items);
        Assert.Equal(1, soloVendibles.Items[0].Id);

        var evento1 = await ObtenerEventoAsync(admin, 1);
        var fecha = DateOnly.FromDateTime(evento1.FechaCelebracion).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var porFecha = await admin.GetFromJsonAsync<ResultadoPaginadoDto<EventoDto>>(
            $"/api/eventos?fechaDesde={fecha}&fechaHasta={fecha}", JsonOptions);
        Assert.Single(porFecha!.Items);
        Assert.Equal(1, porFecha.Items[0].Id);

        var rangoInvertido = await admin.GetAsync($"/api/eventos?fechaDesde={fecha}&fechaHasta=2020-01-01");
        await VerificarProblemaAsync(rangoInvertido, HttpStatusCode.BadRequest, "DATOS_INVALIDOS");

        var tamanoInvalido = await admin.GetAsync("/api/eventos?tamanoPagina=0");
        Assert.Equal(HttpStatusCode.BadRequest, tamanoInvalido.StatusCode);
    }

    [Fact]
    public async Task Eventos_AdminCreaEditaYDesactiva()
    {
        using var admin = await ClienteConRolAsync("admin@gmail.com", PasswordAdmin);
        var fecha = FechaPeru.Ahora.AddDays(20);

        var crear = await admin.PostAsJsonAsync("/api/eventos", new CrearEventoRequest
        {
            Nombre = "Evento de prueba",
            FechaCelebracion = fecha,
            PrecioEntrada = 12.50m,
            CapacidadTotal = 20
        }, JsonOptions);

        Assert.Equal(HttpStatusCode.Created, crear.StatusCode);
        var creado = await crear.Content.ReadFromJsonAsync<EventoDto>(JsonOptions);
        Assert.NotNull(creado);
        Assert.EndsWith($"/api/eventos/{creado!.Id}", crear.Headers.Location?.OriginalString);
        Assert.Equal("Evento de prueba", creado.Nombre);
        Assert.Equal(EstadoEvento.Activo, creado.Estado);
        Assert.Equal(20, creado.EntradasDisponibles);

        var detalle = await ObtenerEventoAsync(admin, creado.Id);
        Assert.Equal(12.50m, detalle.PrecioEntrada);

        var actualizar = await admin.PutAsJsonAsync($"/api/eventos/{creado.Id}", new ActualizarEventoRequest
        {
            Nombre = "Evento editado",
            FechaCelebracion = fecha.AddDays(5),
            PrecioEntrada = 15m,
            CapacidadTotal = 30
        }, JsonOptions);

        Assert.Equal(HttpStatusCode.OK, actualizar.StatusCode);
        var actualizado = await actualizar.Content.ReadFromJsonAsync<EventoDto>(JsonOptions);
        Assert.NotNull(actualizado);
        Assert.Equal("Evento editado", actualizado!.Nombre);
        Assert.Equal(15m, actualizado.PrecioEntrada);
        Assert.Equal(30, actualizado.CapacidadTotal);

        var desactivar = await admin.DeleteAsync($"/api/eventos/{creado.Id}");
        Assert.Equal(HttpStatusCode.NoContent, desactivar.StatusCode);
        var repetir = await admin.DeleteAsync($"/api/eventos/{creado.Id}");
        Assert.Equal(HttpStatusCode.NoContent, repetir.StatusCode);

        var inactivo = await ObtenerEventoAsync(admin, creado.Id);
        Assert.Equal(EstadoEvento.Inactivo, inactivo.Estado);

        var inexistente = await admin.DeleteAsync("/api/eventos/999");
        await VerificarProblemaAsync(inexistente, HttpStatusCode.NotFound, "EVENTO_NO_ENCONTRADO");

        var pasada = await admin.PostAsJsonAsync("/api/eventos", new CrearEventoRequest
        {
            Nombre = "Evento pasado",
            FechaCelebracion = FechaPeru.Ahora.AddDays(-1),
            PrecioEntrada = 10m,
            CapacidadTotal = 10
        }, JsonOptions);
        await VerificarProblemaAsync(pasada, HttpStatusCode.BadRequest, "DATOS_INVALIDOS");
    }

    [Fact]
    public async Task EditarEvento_NoPermiteCapacidadMenorAVendidas()
    {
        using var vendedor = await ClienteConRolAsync("vendedor@gmail.com", PasswordVendedor);
        using var admin = await ClienteConRolAsync("admin@gmail.com", PasswordAdmin);
        await RegistrarVentaAsync(vendedor, 1, 2);

        var evento = await ObtenerEventoAsync(admin, 1);
        var request = new ActualizarEventoRequest
        {
            Nombre = "Concierto editado",
            FechaCelebracion = evento.FechaCelebracion,
            PrecioEntrada = 55m,
            CapacidadTotal = 1
        };

        var insuficiente = await admin.PutAsJsonAsync("/api/eventos/1", request, JsonOptions);
        await VerificarProblemaAsync(insuficiente, HttpStatusCode.Conflict, "CAPACIDAD_MENOR_A_VENDIDAS");

        var sinCambios = await ObtenerEventoAsync(admin, 1);
        Assert.Equal(5, sinCambios.CapacidadTotal);
        Assert.Equal(2, sinCambios.EntradasVendidas);

        request.CapacidadTotal = 2;
        var exacta = await admin.PutAsJsonAsync("/api/eventos/1", request, JsonOptions);
        Assert.Equal(HttpStatusCode.OK, exacta.StatusCode);

        var actualizado = await exacta.Content.ReadFromJsonAsync<EventoDto>(JsonOptions);
        Assert.NotNull(actualizado);
        Assert.Equal(2, actualizado!.CapacidadTotal);
        Assert.Equal(2, actualizado.EntradasVendidas);
        Assert.Equal(0, actualizado.EntradasDisponibles);
    }

    [Fact]
    public async Task VentasConcurrentes_NoSuperanElCupo()
    {
        using var vendedor = await ClienteConRolAsync("vendedor@gmail.com", PasswordVendedor);

        var tareas = Enumerable.Range(0, 10).Select(async _ =>
        {
            using var response = await vendedor.PostAsJsonAsync("/api/ventas",
                new CrearVentaRequest { EventoId = 1, Cantidad = 1 }, JsonOptions);

            if (response.StatusCode == HttpStatusCode.Created)
                return "OK";

            if (response.StatusCode == HttpStatusCode.Conflict)
            {
                var problema = await response.Content.ReadFromJsonAsync<JsonElement>();
                return problema.GetProperty("codigo").GetString() ?? "SIN_CODIGO";
            }

            return $"HTTP {(int)response.StatusCode}";
        });

        var resultados = await Task.WhenAll(tareas);

        Assert.Equal(5, resultados.Count(r => r == "OK"));
        Assert.Equal(5, resultados.Count(r => r == "SIN_CUPO"));

        var evento = await ObtenerEventoAsync(vendedor, 1);
        Assert.Equal(5, evento.EntradasVendidas);
        Assert.Equal(0, evento.EntradasDisponibles);

        var ventas = await vendedor.GetFromJsonAsync<List<VentaDto>>("/api/ventas", JsonOptions);
        Assert.NotNull(ventas);
        Assert.Equal(5, ventas!.Count);
        Assert.All(ventas, venta => Assert.Equal(EstadoVenta.Confirmada, venta.Estado));
    }

    private HttpClient CrearCliente(string? token = null)
    {
        var cliente = _factory.CreateClient();

        if (!string.IsNullOrWhiteSpace(token))
            cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        return cliente;
    }

    private async Task<LoginResponse> IniciarSesionAsync(string email, string password)
    {
        using var cliente = _factory.CreateClient();
        var response = await cliente.PostAsJsonAsync("/api/auth/login",
            new LoginRequest { Email = email, Password = password }, JsonOptions);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var sesion = await response.Content.ReadFromJsonAsync<LoginResponse>(JsonOptions);
        Assert.NotNull(sesion);
        Assert.False(string.IsNullOrWhiteSpace(sesion!.Token));
        return sesion;
    }

    private async Task<HttpClient> ClienteConRolAsync(string email, string password)
    {
        var sesion = await IniciarSesionAsync(email, password);
        return CrearCliente(sesion.Token);
    }

    private static async Task<VentaDto> RegistrarVentaAsync(HttpClient cliente, int eventoId, int cantidad)
    {
        using var response = await cliente.PostAsJsonAsync("/api/ventas",
            new CrearVentaRequest { EventoId = eventoId, Cantidad = cantidad }, JsonOptions);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var venta = await response.Content.ReadFromJsonAsync<VentaDto>(JsonOptions);
        Assert.NotNull(venta);
        return venta!;
    }

    private static async Task<EventoDto> ObtenerEventoAsync(HttpClient cliente, int id)
    {
        var response = await cliente.GetAsync($"/api/eventos/{id}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var evento = await response.Content.ReadFromJsonAsync<EventoDto>(JsonOptions);
        Assert.NotNull(evento);
        return evento!;
    }

    private static async Task<JsonElement> VerificarProblemaAsync(
        HttpResponseMessage response, HttpStatusCode estadoEsperado, string codigoEsperado)
    {
        Assert.Equal(estadoEsperado, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        var problema = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(codigoEsperado, problema.GetProperty("codigo").GetString());
        Assert.False(string.IsNullOrWhiteSpace(problema.GetProperty("traceId").GetString()));
        return problema;
    }
}
