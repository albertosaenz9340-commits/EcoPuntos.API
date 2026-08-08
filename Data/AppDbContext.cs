using EcoPuntos.API.Models;
using Microsoft.EntityFrameworkCore;

namespace EcoPuntos.API.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<PuntoReciclaje> PuntosReciclaje => Set<PuntoReciclaje>();
    public DbSet<Residuo> Residuos => Set<Residuo>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Relación 1:N explícita: PuntoReciclaje (1) -> Residuo (N)
        modelBuilder.Entity<Residuo>()
            .HasOne(r => r.PuntoReciclaje)
            .WithMany(p => p.ResiduosAceptados)
            .HasForeignKey(r => r.PuntoReciclajeId)
            .OnDelete(DeleteBehavior.Cascade);

        // ---- Seed data para pruebas/demo ----
        modelBuilder.Entity<PuntoReciclaje>().HasData(
            new PuntoReciclaje
            {
                Id = 1,
                Nombre = "EcoPunto Norte",
                Direccion = "Cra. 51B #79-45",
                Ciudad = "Barranquilla"
            },
            new PuntoReciclaje
            {
                Id = 2,
                Nombre = "EcoPunto Centro",
                Direccion = "Cl. 30 #45-10",
                Ciudad = "Barranquilla"
            }
        );

        modelBuilder.Entity<Residuo>().HasData(
            new Residuo
            {
                Id = 1,
                Nombre = "Botella PET",
                Categoria = "Plástico",
                EsReciclable = true,
                PuntoReciclajeId = 1
            },
            new Residuo
            {
                Id = 2,
                Nombre = "Frasco de vidrio",
                Categoria = "Vidrio",
                EsReciclable = true,
                PuntoReciclajeId = 1
            },
            new Residuo
            {
                Id = 3,
                Nombre = "Caja de cartón",
                Categoria = "Cartón",
                EsReciclable = true,
                PuntoReciclajeId = 2
            },
            new Residuo
            {
                Id = 4,
                Nombre = "Restos de comida",
                Categoria = "Orgánico",
                EsReciclable = false,
                PuntoReciclajeId = 2
            }
        );
    }
}
