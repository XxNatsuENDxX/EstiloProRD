namespace SalonBarberia.Core.Dominio;

/// <summary>
/// Registro de comisión generada para un barbero al completarse una cita.
/// </summary>
public class Comision
{
    public int Id { get; private set; }
    public int CitaId { get; private set; }
    public int BarberoId { get; private set; }
    public DateTime Fecha { get; private set; }
    public decimal MontoServicio { get; private set; }
    public decimal CostoInsumo { get; private set; }
    public decimal MontoComision { get; private set; }
    public EstadoComision Estado { get; private set; } = EstadoComision.Pendiente;

    public Cita? Cita { get; private set; }
    public Barbero? Barbero { get; private set; }

    protected Comision()
    {
    }

    public Comision(Cita cita, decimal costoInsumo, decimal montoComision)
    {
        if (cita is null)
            throw new ReglaNegocioException("La cita es obligatoria para generar la comisión.");

        if (cita.Barbero is null)
            throw new ReglaNegocioException("La cita debe tener un barbero asignado.");

        if (montoComision < 0)
            throw new ReglaNegocioException("El monto de comisión no puede ser negativo.");

        Cita = cita;
        CitaId = cita.Id;
        Barbero = cita.Barbero;
        BarberoId = cita.BarberoId;
        Fecha = cita.FechaHoraInicio;
        MontoServicio = cita.PrecioCobrado;
        CostoInsumo = Math.Round(costoInsumo, 2, MidpointRounding.AwayFromZero);
        MontoComision = Math.Round(montoComision, 2, MidpointRounding.AwayFromZero);
        Estado = EstadoComision.Pendiente;
    }

    public void MarcarComoPagada()
    {
        if (Estado == EstadoComision.Pagada)
            throw new ReglaNegocioException("Esta comisión ya fue marcada como pagada.");

        Estado = EstadoComision.Pagada;
    }

    public string BarberoNombre => Barbero?.Nombre ?? $"Barbero #{BarberoId}";
    public string FechaTexto => Fecha.ToString("dd/MM/yyyy HH:mm");
    public string EstadoTexto => Estado == EstadoComision.Pagada ? "Pagada" : "Pendiente";
}
