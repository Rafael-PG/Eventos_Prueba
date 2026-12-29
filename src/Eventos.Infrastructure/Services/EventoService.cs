using Eventos.Application.DTOs;
using Eventos.Application.Interfaces;
using Eventos.Domain.Enums;
using Eventos.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Eventos.Infrastructure.Services;

public class EventoService : IEventoService
{
    private readonly ApplicationDbContext _context;

    public EventoService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<EventoDto>> ListarAsync(bool soloVendibles, CancellationToken cancellationToken = default)
    {
        var consulta = _context.Eventos.AsNoTracking();

        if (soloVendibles)
        {
            var ahora = DateTime.UtcNow;
            consulta = consulta.Where(e =>
                e.Estado == EstadoEvento.Activo &&
                e.FechaCelebracion > ahora &&
                e.CapacidadTotal > (_context.Ventas
                    .Where(v => v.EventoId == e.Id && v.Estado == EstadoVenta.Confirmada)
                    .Sum(v => (int?)v.Cantidad) ?? 0));
        }

        return await consulta
            .OrderBy(e => e.FechaCelebracion)
            .Select(e => new EventoDto
            {
                Id = e.Id,
                Nombre = e.Nombre,
                FechaCelebracion = e.FechaCelebracion,
                PrecioEntrada = e.PrecioEntrada,
                CapacidadTotal = e.CapacidadTotal,
                EntradasVendidas = _context.Ventas
                    .Where(v => v.EventoId == e.Id && v.Estado == EstadoVenta.Confirmada)
                    .Sum(v => (int?)v.Cantidad) ?? 0,
                EntradasDisponibles = e.CapacidadTotal - (_context.Ventas
                    .Where(v => v.EventoId == e.Id && v.Estado == EstadoVenta.Confirmada)
                    .Sum(v => (int?)v.Cantidad) ?? 0),
                Estado = e.Estado
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<EventoDto?> ObtenerPorIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return await _context.Eventos
            .AsNoTracking()
            .Where(e => e.Id == id)
            .Select(e => new EventoDto
            {
                Id = e.Id,
                Nombre = e.Nombre,
                FechaCelebracion = e.FechaCelebracion,
                PrecioEntrada = e.PrecioEntrada,
                CapacidadTotal = e.CapacidadTotal,
                EntradasVendidas = _context.Ventas
                    .Where(v => v.EventoId == e.Id && v.Estado == EstadoVenta.Confirmada)
                    .Sum(v => (int?)v.Cantidad) ?? 0,
                EntradasDisponibles = e.CapacidadTotal - (_context.Ventas
                    .Where(v => v.EventoId == e.Id && v.Estado == EstadoVenta.Confirmada)
                    .Sum(v => (int?)v.Cantidad) ?? 0),
                Estado = e.Estado
            })
            .FirstOrDefaultAsync(cancellationToken);
    }
}
