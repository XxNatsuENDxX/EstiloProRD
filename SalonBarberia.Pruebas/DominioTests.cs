using SalonBarberia.Core.Dominio;
using Xunit;

namespace SalonBarberia.Pruebas;

public class DominioTests
{
    [Fact]
    public void Polimorfismo_ServicioBasicoYServicioTecnico_CalculanComisionDistinta()
    {
        // Mismo precio (RD$1,000) y mismo porcentaje (50%), pero distinto tipo de servicio
        var insumo = new Insumo("Tinte", stockInicial: 5, stockMinimo: 2, costoUnitario: 300m);
        Servicio basico = new ServicioBasico("Corte Premium", 1000m, 45);
        Servicio tecnico = new ServicioTecnico("Tinte", 1000m, 60, insumo, cantidadInsumo: 1);

        Assert.Equal(0m, basico.CalcularCostoInsumo());
        Assert.Equal(500m, basico.CalcularComision(50m));

        Assert.Equal(300m, tecnico.CalcularCostoInsumo());
        Assert.Equal(350m, tecnico.CalcularComision(50m)); // (1000 - 300) * 50%
    }

    [Fact]
    public void ServicioTecnico_CostoInsumoMayorAlPrecio_RetornaComisionCeroNoNegativa()
    {
        var insumo = new Insumo("Keratina Cara", stockInicial: 4, stockMinimo: 1, costoUnitario: 1200m);
        var servicio = new ServicioTecnico("Tratamiento", 1000m, 60, insumo, cantidadInsumo: 1);

        Assert.Equal(0m, servicio.CalcularComision(50m));
    }

    [Fact]
    public void Insumo_DescontarMasQueStock_LanzaExcepcionYNoAlteraStock()
    {
        var insumo = new Insumo("Peróxido", stockInicial: 2, stockMinimo: 2, costoUnitario: 100m);

        Assert.True(insumo.EstaBajoStockMinimo()); // Caso límite: Stock == StockMinimo
        Assert.Throws<ReglaNegocioException>(() => insumo.Descontar(3));
        Assert.Equal(2, insumo.Stock);
    }

    [Fact]
    public void Cita_HorarioLimiteExacto8AMa8PM_EsValidaYPermiteCitasConsecutivas()
    {
        var cliente = new Cliente("Carlos Mejía", "809-555-0101");
        var barbero = new Barbero("Marcos", "Barbería", 50m);
        var servicio = new ServicioBasico("Corte", 500m, 30);

        DateTime dia = DateTime.Today.AddDays(1);
        var citaApertura = new Cita(cliente, barbero, servicio, dia.AddHours(8));
        var citaConsecutiva = new Cita(cliente, barbero, servicio, dia.AddHours(8).AddMinutes(30));
        var citaCierre = new Cita(cliente, barbero, servicio, dia.AddHours(19).AddMinutes(30)); // Termina exacto 20:00

        Assert.False(citaApertura.SeSolapaCon(citaConsecutiva.FechaHoraInicio, citaConsecutiva.FechaHoraFin));
        Assert.Equal(dia.AddHours(20), citaCierre.FechaHoraFin);
    }

    [Fact]
    public void Cita_FueraDeHorarioSalon_LanzaExcepcion()
    {
        var cliente = new Cliente("Ana", "809-555-0102");
        var barbero = new Barbero("Elena", "Color", 45m);
        var servicio = new ServicioBasico("Corte", 500m, 30);

        DateTime dia = DateTime.Today.AddDays(1);
        Assert.Throws<ReglaNegocioException>(() => new Cita(cliente, barbero, servicio, dia.AddHours(7).AddMinutes(45)));
        Assert.Throws<ReglaNegocioException>(() => new Cita(cliente, barbero, servicio, dia.AddHours(19).AddMinutes(45)));
    }

    [Fact]
    public void Cita_TransicionesDeEstado_RespetaReglaRN02()
    {
        var cliente = new Cliente("Luis", "809-555-0103");
        var barbero = new Barbero("Joel", "Cortes", 40m);
        var servicio = new ServicioBasico("Corte", 500m, 30);
        var cita = new Cita(cliente, barbero, servicio, DateTime.Today.AddDays(1).AddHours(10));

        // No puede completarse directo desde Pendiente
        Assert.Throws<ReglaNegocioException>(() => cita.Completar());

        cita.Iniciar();
        Assert.Equal(EstadoCita.EnAtencion, cita.Estado);

        cita.Completar();
        Assert.Equal(EstadoCita.Completada, cita.Estado);

        // Estado terminal no permite cancelar ni reiniciar
        Assert.Throws<ReglaNegocioException>(() => cita.Cancelar());
        Assert.Throws<ReglaNegocioException>(() => cita.Iniciar());
    }
}
