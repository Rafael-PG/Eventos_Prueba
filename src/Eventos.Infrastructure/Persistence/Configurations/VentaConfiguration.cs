using Eventos.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Eventos.Infrastructure.Persistence.Configurations;

public class VentaConfiguration : IEntityTypeConfiguration<Venta>
{
    public void Configure(EntityTypeBuilder<Venta> builder)
    {
        builder.ToTable("Ventas");
        builder.HasKey(v => v.Id);

        builder.Property(v => v.Cantidad).IsRequired();
        builder.Property(v => v.ImporteTotal).HasColumnType("decimal(18,2)").IsRequired();
        builder.Property(v => v.FechaVenta).HasPrecision(0).IsRequired();
        builder.Property(v => v.Estado)
            .HasConversion<string>()
            .HasMaxLength(10)
            .IsRequired();
        builder.Property(v => v.FechaAnulacion).HasPrecision(0);

        builder.HasOne(v => v.Evento)
            .WithMany(e => e.Ventas)
            .HasForeignKey(v => v.EventoId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(v => v.Vendedor)
            .WithMany()
            .HasForeignKey(v => v.VendedorId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(v => v.AnuladaPorUsuario)
            .WithMany()
            .HasForeignKey(v => v.AnuladaPorUsuarioId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasIndex(v => new { v.EventoId, v.Estado });
        builder.HasIndex(v => v.VendedorId);
    }
}
