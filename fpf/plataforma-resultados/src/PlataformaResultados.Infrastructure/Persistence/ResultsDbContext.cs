using Microsoft.EntityFrameworkCore;
using PlataformaResultados.Domain.Entities;
using System.Reflection.Emit;

namespace PlataformaResultados.Infrastructure.Persistence;

public sealed class ResultsDbContext : DbContext
{
    public ResultsDbContext(DbContextOptions<ResultsDbContext> options)
        : base(options)
    {
    }

    public DbSet<Game> Games => Set<Game>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ResultsDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}