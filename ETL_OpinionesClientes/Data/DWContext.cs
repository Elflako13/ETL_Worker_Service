using ETL_OpinionesClientes.Models;
using Microsoft.EntityFrameworkCore;

namespace ETL_OpinionesClientes.Data;

public class DWContext : DbContext
{
    public DWContext(DbContextOptions<DWContext> options) : base(options) { }

    public DbSet<DimTiempo> DimTiempos { get; set; }
    public DbSet<DimProducto> DimProductos { get; set; }
    public DbSet<DimCliente> DimClientes { get; set; }
    public DbSet<DimFuente> DimFuentes { get; set; }
    public DbSet<DimSentimiento> DimSentimientos { get; set; }
    public DbSet<FactOpinion> FactOpiniones { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<DimTiempo>().ToTable("DIM_TIEMPO")
            .HasKey(e => e.IdTiempo);

        modelBuilder.Entity<DimProducto>().ToTable("DIM_PRODUCTO")
            .HasKey(e => e.IdProducto);

        modelBuilder.Entity<DimCliente>().ToTable("DIM_CLIENTE")
            .HasKey(e => e.IdCliente);

        modelBuilder.Entity<DimFuente>().ToTable("DIM_FUENTE")
            .HasKey(e => e.IdFuente);

        modelBuilder.Entity<DimSentimiento>().ToTable("DIM_SENTIMIENTO")
            .HasKey(e => e.IdSentimiento);

        modelBuilder.Entity<FactOpinion>().ToTable("FACT_OPINIONES")
    .HasKey(e => e.IdOpinion);
    }
}