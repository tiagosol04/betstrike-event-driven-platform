using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PlataformaResultados.Domain.Entities;

namespace PlataformaResultados.Infrastructure.Persistence.Configurations;

public sealed class GameConfiguration : IEntityTypeConfiguration<Game>
{
    public void Configure(EntityTypeBuilder<Game> builder)
    {
        builder.ToTable("Jogos");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.CodigoJogo)
            .IsRequired()
            .HasMaxLength(20);

        builder.HasIndex(x => x.CodigoJogo)
            .IsUnique();

        builder.Property(x => x.DataJogo)
            .IsRequired();

        builder.Property(x => x.HoraInicio)
            .IsRequired();

        builder.Property(x => x.EquipaCasa)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(x => x.EquipaFora)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(x => x.GolosCasa)
            .IsRequired()
            .HasDefaultValue(0);

        builder.Property(x => x.GolosFora)
            .IsRequired()
            .HasDefaultValue(0);

        builder.Property(x => x.Estado)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(x => x.CreatedAtUtc)
            .IsRequired();

        builder.Property(x => x.UpdatedAtUtc)
            .IsRequired();

        builder.HasCheckConstraint("CK_Jogos_GolosCasa", "[GolosCasa] >= 0");
        builder.HasCheckConstraint("CK_Jogos_GolosFora", "[GolosFora] >= 0");
        builder.HasCheckConstraint("CK_Jogos_EquipasDiferentes", "[EquipaCasa] <> [EquipaFora]");
        builder.HasCheckConstraint("CK_Jogos_Estado", "[Estado] IN (1,2,3,4,5)");
    }
}