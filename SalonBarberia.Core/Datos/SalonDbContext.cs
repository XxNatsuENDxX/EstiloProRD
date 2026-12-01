using Microsoft.EntityFrameworkCore;
using SalonBarberia.Core.Dominio;

namespace SalonBarberia.Core.Datos;

/// <summary>
/// Contexto de Entity Framework Core para las 6 tablas de EstiloPro RD en SQL Server LocalDB.
/// </summary>
public class SalonDbContext : DbContext
{
    public const string CadenaConexionPorDefecto =
        "Server=(localdb)\\MSSQLLocalDB;Database=EstiloProRD;Trusted_Connection=True;TrustServerCertificate=True;";

    public DbSet<Cliente> Clientes => Set<Cliente>();
    public DbSet<Barbero> Barberos => Set<Barbero>();
    public DbSet<Insumo> Insumos => Set<Insumo>();
    public DbSet<Servicio> Servicios => Set<Servicio>();
    public DbSet<Cita> Citas => Set<Cita>();
    public DbSet<Comision> Comisiones => Set<Comision>();

    public SalonDbContext()
    {
    }

    public SalonDbContext(DbContextOptions<SalonDbContext> options) : base(options)
    {
    }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (!optionsBuilder.IsConfigured)
        {
            optionsBuilder.UseSqlServer(CadenaConexionPorDefecto);
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Cliente>(e =>
        {
            e.ToTable("Clientes");
            e.HasKey(x => x.Id);
            e.Property(x => x.Nombre).HasMaxLength(120).IsRequired();
            e.Property(x => x.Telefono).HasMaxLength(30).IsRequired();
        });

        modelBuilder.Entity<Barbero>(e =>
        {
            e.ToTable("Barberos");
            e.HasKey(x => x.Id);
            e.Property(x => x.Nombre).HasMaxLength(120).IsRequired();
            e.Property(x => x.Especialidad).HasMaxLength(120).IsRequired();
            e.Property(x => x.PorcentajeComision).HasColumnType("decimal(10,2)");
        });

        modelBuilder.Entity<Insumo>(e =>
        {
            e.ToTable("Insumos");
            e.HasKey(x => x.Id);
            e.Property(x => x.Nombre).HasMaxLength(120).IsRequired();
            e.Property(x => x.CostoUnitario).HasColumnType("decimal(10,2)");
            e.HasIndex(x => x.Nombre).IsUnique();
        });

        // Herencia TPH: ServicioBasico y ServicioTecnico comparten la tabla Servicios
        modelBuilder.Entity<Servicio>(e =>
        {
            e.ToTable("Servicios");
            e.HasKey(x => x.Id);
            e.Property(x => x.Nombre).HasMaxLength(120).IsRequired();
            e.Property(x => x.Precio).HasColumnType("decimal(10,2)");
            e.HasIndex(x => x.Nombre).IsUnique();

            e.HasDiscriminator<string>("TipoServicio")
                .HasValue<ServicioBasico>("Basico")
                .HasValue<ServicioTecnico>("Tecnico");
        });

        modelBuilder.Entity<ServicioTecnico>(e =>
        {
            e.HasOne(x => x.Insumo)
                .WithMany()
                .HasForeignKey(x => x.InsumoId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Cita>(e =>
        {
            e.ToTable("Citas");
            e.HasKey(x => x.Id);
            e.Property(x => x.PrecioCobrado).HasColumnType("decimal(10,2)");

            e.HasOne(x => x.Cliente)
                .WithMany()
                .HasForeignKey(x => x.ClienteId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(x => x.Barbero)
                .WithMany()
                .HasForeignKey(x => x.BarberoId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(x => x.Servicio)
                .WithMany()
                .HasForeignKey(x => x.ServicioId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Comision>(e =>
        {
            e.ToTable("Comisiones");
            e.HasKey(x => x.Id);
            e.Property(x => x.MontoServicio).HasColumnType("decimal(10,2)");
            e.Property(x => x.CostoInsumo).HasColumnType("decimal(10,2)");
            e.Property(x => x.MontoComision).HasColumnType("decimal(10,2)");
            e.HasIndex(x => x.CitaId).IsUnique();

            e.HasOne(x => x.Cita)
                .WithMany()
                .HasForeignKey(x => x.CitaId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(x => x.Barbero)
                .WithMany()
                .HasForeignKey(x => x.BarberoId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
