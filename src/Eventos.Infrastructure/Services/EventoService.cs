using Eventos.Application.Common;
using Eventos.Application.DTOs;
using Eventos.Application.Interfaces;
using Eventos.Domain.Entities;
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

    public async Task<Resultado<ResultadoPaginadoDto<EventoDto>>> ListarAsync(FiltroEventosRequest filtro, CancellationToken cancellationToken = default)
    {
        if (filtro.FechaDesde.HasValue && filtro.FechaHasta.HasValue && filtro.FechaDesde.Value > filtro.FechaHasta.Value)
            return Resultado<ResultadoPaginadoDto<EventoDto>>.Error(CodigosResultado.DatosInvalidos,
                "La fecha desde no puede ser mayor que la fecha hasta.");

        var consulta = _context.Eventos.AsNoTracking();

        if (filtro.SoloVendibles)
        {
            var ahora = DateTime.UtcNow;
            consulta = consulta.Where(e =>
                e.Estado == EstadoEvento.Activo &&
                e.FechaCelebracion > ahora &&
                e.CapacidadTotal > (_context.Ventas
                    .Where(v => v.EventoId == e.Id && v.Estado == EstadoVenta.Confirmada)
                    .Sum(v => (int?)v.Cantidad) ?? 0));
        }

        if (!string.IsNullOrWhiteSpace(filtro.Nombre))
        {
            var nombre = filtro.Nombre.Trim();
            consulta = consulta.Where(e => e.Nombre.Contains(nombre));
        }

        if (filtro.FechaDesde.HasValue)
        {
            var desde = filtro.FechaDesde.Value.ToDateTime(TimeOnly.MinValue);
            consulta = consulta.Where(e => e.FechaCelebracion >= desde);
        }

        if (filtro.FechaHasta.HasValue)
        {
            var hasta = filtro.FechaHasta.Value.ToDateTime(TimeOnly.MinValue).AddDays(1);
            consulta = consulta.Where(e => e.FechaCelebracion < hasta);
        }

        var totalRegistros = await consulta.CountAsync(cancellationToken);

        var items = await consulta
            .OrderBy(e => e.FechaCelebracion)
            .ThenBy(e => e.Id)
            .Skip((filtro.Pagina - 1) * filtro.TamanoPagina)
            .Take(filtro.TamanoPagina)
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

        var totalPaginas = totalRegistros == 0
            ? 0
            : (int)Math.Ceiling(totalRegistros / (double)filtro.TamanoPagina);

        return Resultado<ResultadoPaginadoDto<EventoDto>>.Ok(new ResultadoPaginadoDto<EventoDto>
        {
            Items = items,
            Pagina = filtro.Pagina,
            TamanoPagina = filtro.TamanoPagina,
            TotalRegistros = totalRegistros,
            TotalPaginas = totalPaginas
        });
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

    public async Task<Resultado<EventoDto>> CrearAsync(CrearEventoRequest request, CancellationToken cancellationToken = default)
    {
        var fecha = request.FechaCelebracion!.Value;
        if (fecha <= DateTime.UtcNow)
            return Resultado<EventoDto>.Error(CodigosResultado.DatosInvalidos, "La fecha de celebración debe ser futura.");

        var evento = new Evento
        {
            Nombre = request.Nombre.Trim(),
            FechaCelebracion = fecha,
            PrecioEntrada = request.PrecioEntrada,
            CapacidadTotal = request.CapacidadTotal,
            Estado = EstadoEvento.Activo
        };

        _context.Eventos.Add(evento);
        await _context.SaveChangesAsync(cancellationToken);

        var creado = await ObtenerPorIdAsync(evento.Id, cancellationToken);
        return Resultado<EventoDto>.Ok(creado!);
    }

    public async Task<Resultado<EventoDto>> ActualizarAsync(int id, ActualizarEventoRequest request, CancellationToken cancellationToken = default)
    {
        var fecha = request.FechaCelebracion!.Value;
        if (fecha <= DateTime.UtcNow)
            return Resultado<EventoDto>.Error(CodigosResultado.DatosInvalidos, "La fecha de celebración debe ser futura.");

        await using var transaccion = await _context.Database.BeginTransactionAsync(cancellationToken);

        var evento = await _context.Eventos
            .FromSqlInterpolated($"SELECT * FROM dbo.Eventos WITH (UPDLOCK, HOLDLOCK) WHERE Id = {id}")
            .FirstOrDefaultAsync(cancellationToken);

        if (evento is null)
        {
            await transaccion.RollbackAsync(cancellationToken);
            return Resultado<EventoDto>.Error(CodigosResultado.EventoNoEncontrado, "No existe un evento con el id indicado.");
        }

        var vendidas = await _context.Ventas
            .Where(v => v.EventoId == id && v.Estado == EstadoVenta.Confirmada)
            .SumAsync(v => (int?)v.Cantidad, cancellationToken) ?? 0;

        if (request.CapacidadTotal < vendidas)
        {
            await transaccion.RollbackAsync(cancellationToken);
            return Resultado<EventoDto>.Error(CodigosResultado.CapacidadMenorAVendidas,
                $"La capacidad no puede ser menor a las entradas ya vendidas ({vendidas}).");
        }

        evento.Nombre = request.Nombre.Trim();
        evento.FechaCelebracion = fecha;
        evento.PrecioEntrada = request.PrecioEntrada;
        evento.CapacidadTotal = request.CapacidadTotal;

        await _context.SaveChangesAsync(cancellationToken);
        await transaccion.CommitAsync(cancellationToken);

        var actualizado = await ObtenerPorIdAsync(id, cancellationToken);
        return Resultado<EventoDto>.Ok(actualizado!);
    }

    public async Task<Resultado<EventoDto>> DesactivarAsync(int id, CancellationToken cancellationToken = default)
    {
        var evento = await _context.Eventos.FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

        if (evento is null)
            return Resultado<EventoDto>.Error(CodigosResultado.EventoNoEncontrado, "No existe un evento con el id indicado.");

        if (evento.Estado != EstadoEvento.Inactivo)
        {
            evento.Estado = EstadoEvento.Inactivo;
            await _context.SaveChangesAsync(cancellationToken);
        }

        var desactivado = await ObtenerPorIdAsync(id, cancellationToken);
        return Resultado<EventoDto>.Ok(desactivado!, "Evento desactivado correctamente.");
    }
}
