using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using SalonBarberia.Core.Datos;
using SalonBarberia.Core.Dominio;
using SalonBarberia.Core.Logica;
using Xunit;

namespace SalonBarberia.Pruebas;

public class ServiciosIntegracionTests
{
    private static (SqliteConnection Conexion, SalonDbContext Db) CrearBaseEnMemoria()
    {
        var conexion = new SqliteConnection("DataSource=:memory:");
        conexion.Open();

        var opciones = new DbContextOptionsBuilder<SalonDbContext>()
            .UseSqlite(conexion)
            .Options;

        var db = new SalonDbContext(opciones);
        db.Database.EnsureCreated();
        return (conexion, db);
    }

    [Fact]
    public void AgendarCita_DetectaSolapamientoParaMismoBarbero_RN01()
    {
        var (conexion, db) = CrearBaseEnMemoria();
        using (conexion)
        using (db)
        {
            var catalogo = new CatalogoService(db);
            var citas = new CitaService(db);

            var cliente = catalogo.CrearCliente("Carlos", "809-555-0001");
            var barbero = catalogo.CrearBarbero("Marcos", "Clásica", 50m);
            var servicio = catalogo.CrearServicioBasico("Corte", 500m, 60);

            DateTime manana10 = DateTime.Today.AddDays(1).AddHours(10);
            citas.AgendarCita(cliente.Id, barbero.Id, servicio.Id, manana10);

            // Choque parcial a las 10:30
            Assert.Throws<ReglaNegocioException>(() =>
                citas.AgendarCita(cliente.Id, barbero.Id, servicio.Id, manana10.AddMinutes(30)));

            // Consecutiva exacta a las 11:00 debe permitirse
            var segunda = citas.AgendarCita(cliente.Id, barbero.Id, servicio.Id, manana10.AddHours(1));
            Assert.Equal(EstadoCita.Pendiente, segunda.Estado);
        }
    }

    [Fact]
    public void CompletarCita_ServicioTecnico_DescuentaStockYGeneraComisionYPersiste_RN03_RN04()
    {
        var (conexion, db) = CrearBaseEnMemoria();
        using (conexion)
        {
            int citaId;
            int insumoId;

            using (db)
            {
                var catalogo = new CatalogoService(db);
                var citaService = new CitaService(db);

                var cliente = catalogo.CrearCliente("Ana", "809-555-0002");
                var barbero = catalogo.CrearBarbero("Elena", "Color", 45m);
                var insumo = catalogo.CrearInsumo("Tinte #4", stockInicial: 5, stockMinimo: 2, costoUnitario: 350m);
                var servicio = catalogo.CrearServicioTecnico("Tinte Completo", 2350m, 90, insumo.Id, cantidadInsumo: 2);

                insumoId = insumo.Id;
                var cita = citaService.AgendarCita(cliente.Id, barbero.Id, servicio.Id, DateTime.Today.AddDays(1).AddHours(9));
                citaId = cita.Id;

                citaService.IniciarCita(citaId);
                var comision = citaService.CompletarCita(citaId);

                // (2350 - (2 * 350)) * 45% = 1650 * 0.45 = 742.50
                Assert.Equal(700m, comision.CostoInsumo);
                Assert.Equal(742.50m, comision.MontoComision);
            }

            // Verificar persistencia real abriendo un nuevo DbContext sobre la misma BD
            var opciones = new DbContextOptionsBuilder<SalonDbContext>().UseSqlite(conexion).Options;
            using var dbVerificacion = new SalonDbContext(opciones);

            var insumoActualizado = dbVerificacion.Insumos.Find(insumoId)!;
            var citaActualizada = dbVerificacion.Citas.Find(citaId)!;
            Assert.Equal(3, insumoActualizado.Stock);
            Assert.Equal(EstadoCita.Completada, citaActualizada.Estado);
            Assert.Single(dbVerificacion.Comisiones);
        }
    }

    [Fact]
    public void CompletarCita_StockInsuficiente_BloqueaSinAlterarEstadoNiInventario_RN03()
    {
        var (conexion, db) = CrearBaseEnMemoria();
        using (conexion)
        using (db)
        {
            var catalogo = new CatalogoService(db);
            var citaService = new CitaService(db);

            var cliente = catalogo.CrearCliente("Sofía", "809-555-0004");
            var barbero = catalogo.CrearBarbero("Elena", "Keratina", 45m);
            var insumo = catalogo.CrearInsumo("Keratina", stockInicial: 1, stockMinimo: 2, costoUnitario: 600m);
            var servicio = catalogo.CrearServicioTecnico("Alisado", 3500m, 120, insumo.Id, cantidadInsumo: 2);

            var cita = citaService.AgendarCita(cliente.Id, barbero.Id, servicio.Id, DateTime.Today.AddDays(1).AddHours(10));
            citaService.IniciarCita(cita.Id);

            Assert.Throws<ReglaNegocioException>(() => citaService.CompletarCita(cita.Id));

            // Verificar rollback limpio
            db.ChangeTracker.Clear();
            Assert.Equal(1, db.Insumos.Find(insumo.Id)!.Stock);
            Assert.Equal(EstadoCita.EnAtencion, db.Citas.Find(cita.Id)!.Estado);
            Assert.Empty(db.Comisiones);
        }
    }

    [Fact]
    public void DesactivarBarberoConCitaActiva_LanzaExcepcion_YPagarComisionYReportesFuncionan()
    {
        var (conexion, db) = CrearBaseEnMemoria();
        using (conexion)
        using (db)
        {
            var catalogo = new CatalogoService(db);
            var citaService = new CitaService(db);
            var reporteService = new ReporteService(db);

            var cliente = catalogo.CrearCliente("Luis", "809-555-0003");
            var barbero = catalogo.CrearBarbero("Joel", "Cortes", 40m);
            var servicio = catalogo.CrearServicioBasico("Corte", 500m, 30);

            DateTime fecha = DateTime.Today.AddDays(1).AddHours(14);
            var cita = citaService.AgendarCita(cliente.Id, barbero.Id, servicio.Id, fecha);

            Assert.Throws<ReglaNegocioException>(() => catalogo.DesactivarBarbero(barbero.Id));

            citaService.IniciarCita(cita.Id);
            var comision = citaService.CompletarCita(cita.Id);
            reporteService.PagarComision(comision.Id);

            // Impedir doble pago
            Assert.Throws<ReglaNegocioException>(() => reporteService.PagarComision(comision.Id));

            var resumen = reporteService.ObtenerResumenPorBarbero(fecha.Date, fecha.Date);
            Assert.Single(resumen);
            Assert.Equal(500m, resumen[0].TotalIngresos);
            Assert.Equal(200m, resumen[0].ComisionesPagadas);
            Assert.Equal(0m, resumen[0].ComisionesPendientes);
        }
    }

    [Fact]
    public void CompletarCita_SiPrecioServicioCambiaDespuesDeAgendar_UsaPrecioCobradoHistorico()
    {
        var (conexion, db) = CrearBaseEnMemoria();
        using (conexion)
        using (db)
        {
            var catalogo = new CatalogoService(db);
            var citaService = new CitaService(db);

            var cliente = catalogo.CrearCliente("Carlos", "809-555-0010");
            var barbero = catalogo.CrearBarbero("Marcos", "Clásica", 50m);
            var servicio = catalogo.CrearServicioBasico("Corte Clásico", 500m, 30);

            var cita = citaService.AgendarCita(cliente.Id, barbero.Id, servicio.Id, DateTime.Today.AddDays(1).AddHours(10));

            // Sube el precio del catálogo antes de atender la cita
            catalogo.ActualizarServicioBasico(servicio.Id, "Corte Clásico", 900m, 30);

            citaService.IniciarCita(cita.Id);
            var comision = citaService.CompletarCita(cita.Id);

            Assert.Equal(500m, comision.MontoServicio);
            Assert.Equal(250m, comision.MontoComision); // 50% de 500, no de 900
        }
    }

    [Fact]
    public void InicializadorBD_CargaDatosIdempotentesYDetectaStockBajo()
    {
        var (conexion, db) = CrearBaseEnMemoria();
        using (conexion)
        using (db)
        {
            InicializadorBD.Inicializar(db);
            InicializadorBD.Inicializar(db); // Segunda llamada no debe duplicar

            Assert.Equal(4, db.Clientes.Count());
            Assert.Equal(3, db.Barberos.Count());
            Assert.Equal(4, db.Servicios.Count());

            var alertas = new ReporteService(db).ObtenerInsumosBajoStock();
            Assert.Contains(alertas, i => i.Nombre == "Keratina Brasileña");
        }
    }
}
