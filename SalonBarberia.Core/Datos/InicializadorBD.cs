using SalonBarberia.Core.Dominio;

namespace SalonBarberia.Core.Datos;

/// <summary>
/// Crea la base de datos si no existe y carga datos ficticios iniciales de Barbería Caribe.
/// </summary>
public static class InicializadorBD
{
    public static void Inicializar(SalonDbContext db)
    {
        db.Database.EnsureCreated();

        if (db.Clientes.Any() || db.Barberos.Any())
            return;

        var clientes = new List<Cliente>
        {
            new("Carlos Mejía", "809-555-0101"),
            new("Ana Rodríguez", "809-555-0102"),
            new("Luis Ramírez", "829-555-0103"),
            new("Sofía Castillo", "849-555-0104")
        };
        db.Clientes.AddRange(clientes);

        var barberos = new List<Barbero>
        {
            new("Marcos Santana", "Barbería Clásica", 50m),
            new("Elena Vargas", "Color y Keratina", 45m),
            new("Joel Peralta", "Cortes Modernos", 40m)
        };
        db.Barberos.AddRange(barberos);

        var tinte = new Insumo("Tinte Profesional #4", stockInicial: 6, stockMinimo: 3, costoUnitario: 350m);
        var keratina = new Insumo("Keratina Brasileña", stockInicial: 2, stockMinimo: 3, costoUnitario: 600m); // En alerta inicial
        var peroxido = new Insumo("Peróxido 20 Vol.", stockInicial: 10, stockMinimo: 4, costoUnitario: 150m);
        var cera = new Insumo("Cera Mate Premium", stockInicial: 8, stockMinimo: 2, costoUnitario: 250m);
        db.Insumos.AddRange(tinte, keratina, peroxido, cera);

        db.SaveChanges();

        var corteClasico = new ServicioBasico("Corte Clásico", 500m, 30);
        var corteBarba = new ServicioBasico("Corte y Barba", 800m, 45);
        var tinteCompleto = new ServicioTecnico("Tinte Completo", 2200m, 90, tinte, 1);
        var alisadoKeratina = new ServicioTecnico("Alisado Keratina", 3500m, 120, keratina, 2);
        db.Servicios.AddRange(corteClasico, corteBarba, tinteCompleto, alisadoKeratina);

        db.SaveChanges();

        DateTime hoy = DateTime.Today;
        var citaCompletada = new Cita(clientes[0], barberos[0], corteBarba, hoy.AddHours(9));
        citaCompletada.Iniciar();
        citaCompletada.Completar();

        var citaPendiente = new Cita(clientes[1], barberos[1], tinteCompleto, hoy.AddHours(11));

        db.Citas.AddRange(citaCompletada, citaPendiente);
        db.SaveChanges();

        decimal costoInsumo = corteBarba.CalcularCostoInsumo();
        decimal montoComision = corteBarba.CalcularComision(barberos[0].PorcentajeComision);
        var comisionInicial = new Comision(citaCompletada, costoInsumo, montoComision);
        db.Comisiones.Add(comisionInicial);
        db.SaveChanges();
    }
}
