using System.Data;
using Dapper;
using Eventos.Application.Common;
using Eventos.Application.DTOs;
using Eventos.Application.Interfaces;
using Eventos.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Eventos.Infrastructure.Services;

public class VentaService : IVentaService
{
    private readonly ApplicationDbContext _context;

    public VentaService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Resultado<VentaDto>> RegistrarAsync(CrearVentaRequest request, int vendedorId, CancellationToken cancellationToken = default)
    {
        var connection = _context.Database.GetDbConnection();
        var comando = new CommandDefinition(
            "dbo.usp_RegistrarVenta",
            new
            {
                EventoId = request.EventoId,
                VendedorId = vendedorId,
                Cantidad = request.Cantidad
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken);

        var sp = await connection.QuerySingleAsync<SpVentaResultado>(comando);

        if (sp.Codigo != CodigosResultado.Ok)
            return Resultado<VentaDto>.Error(sp.Codigo, sp.Mensaje);

        var venta = await ObtenerPorIdAsync(sp.VentaId!.Value, null, cancellationToken);
        return Resultado<VentaDto>.Ok(venta!, sp.Mensaje);
    }

    public async Task<Resultado<VentaDto>> AnularAsync(int ventaId, int administradorId, CancellationToken cancellationToken = default)
    {
        var connection = _context.Database.GetDbConnection();
        var comando = new CommandDefinition(
            "dbo.usp_AnularVenta",
            new
            {
                VentaId = ventaId,
                UsuarioId = administradorId
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken);

        var sp = await connection.QuerySingleAsync<SpVentaResultado>(comando);

        if (sp.Codigo != CodigosResultado.Ok)
            return Resultado<VentaDto>.Error(sp.Codigo, sp.Mensaje);

        var venta = await ObtenerPorIdAsync(ventaId, null, cancellationToken);
        return Resultado<VentaDto>.Ok(venta!, sp.Mensaje);
    }

    public async Task<List<VentaDto>> ListarAsync(int? vendedorId, CancellationToken cancellationToken = default)
    {
        var consulta = _context.Ventas.AsNoTracking();

        if (vendedorId.HasValue)
            consulta = consulta.Where(v => v.VendedorId == vendedorId.Value);

        return await consulta
            .OrderByDescending(v => v.FechaVenta)
            .Select(v => new VentaDto
            {
                Id = v.Id,
                EventoId = v.EventoId,
                EventoNombre = v.Evento.Nombre,
                VendedorId = v.VendedorId,
                VendedorNombre = v.Vendedor.Nombre,
                Cantidad = v.Cantidad,
                ImporteTotal = v.ImporteTotal,
                FechaVenta = v.FechaVenta,
                Estado = v.Estado,
                FechaAnulacion = v.FechaAnulacion
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<VentaDto?> ObtenerPorIdAsync(int id, int? vendedorId, CancellationToken cancellationToken = default)
    {
        var consulta = _context.Ventas
            .AsNoTracking()
            .Where(v => v.Id == id);

        if (vendedorId.HasValue)
            consulta = consulta.Where(v => v.VendedorId == vendedorId.Value);

        return await consulta
            .Select(v => new VentaDto
            {
                Id = v.Id,
                EventoId = v.EventoId,
                EventoNombre = v.Evento.Nombre,
                VendedorId = v.VendedorId,
                VendedorNombre = v.Vendedor.Nombre,
                Cantidad = v.Cantidad,
                ImporteTotal = v.ImporteTotal,
                FechaVenta = v.FechaVenta,
                Estado = v.Estado,
                FechaAnulacion = v.FechaAnulacion
            })
            .FirstOrDefaultAsync(cancellationToken);
    }

    private class SpVentaResultado
    {
        public string Codigo { get; set; } = string.Empty;
        public string Mensaje { get; set; } = string.Empty;
        public int? VentaId { get; set; }
        public decimal? ImporteTotal { get; set; }
        public int? EntradasDisponibles { get; set; }
    }
}
