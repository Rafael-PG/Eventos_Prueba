using Eventos.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Eventos.Infrastructure.Persistence.Configurations;

public class EventoConfiguration : IEntityTypeConfiguration<Evento>
{
    public void Configure(EntityTypeBuilder<Evento> builder)
    {
        builder.ToTable("Eventos");
        builder.HasKey(e => e.Id);

        builder.Property(e => e.Nombre).HasMaxLength(150).IsRequired();
        builder.Property(e => e.FechaCelebracion).HasPrecision(0).IsRequired();
        builder.Property(e => e.PrecioEntrada).HasColumnType("decimal(18,2)").IsRequired();
        builder.Property(e => e.CapacidadTotal).IsRequired();
        builder.Property(e => e.Estado)
            .HasConversion<string>()
            .HasMaxLength(10)
            .IsRequired();

        builder.HasIndex(e => e.Nombre);
        builder.HasIndex(e => e.FechaCelebracion);
    }
}
