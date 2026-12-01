namespace SalonBarberia.Core.Dominio;

/// <summary>
/// Representa una cita agendada entre un cliente, un barbero y un servicio.
/// Controla el horario del salón, la detección de solapamientos y las transiciones de estado.
/// </summary>
public class Cita
{
    public static readonly TimeSpan HoraApertura = new(8, 0, 0);
    public static readonly TimeSpan HoraCierre = new(20, 0, 0);

    public int Id { get; private set; }
    public int ClienteId { get; private set; }
    public int BarberoId { get; private set; }
    public int ServicioId { get; private set; }
    public DateTime FechaHoraInicio { get; private set; }
    public DateTime FechaHoraFin { get; private set; }
    public decimal PrecioCobrado { get; private set; }
    public EstadoCita Estado { get; private set; } = EstadoCita.Pendiente;

    public Cliente? Cliente { get; private set; }
    public Barbero? Barbero { get; private set; }
    public Servicio? Servicio { get; private set; }

    protected Cita()
    {
    }

    public Cita(Cliente cliente, Barbero barbero, Servicio servicio, DateTime fechaHoraInicio)
    {
        if (cliente is null)
            throw new ReglaNegocioException("Debe seleccionar un cliente.");
        if (!cliente.Activo)
            throw new ReglaNegocioException($"El cliente '{cliente.Nombre}' está inactivo.");

        if (barbero is null)
            throw new ReglaNegocioException("Debe seleccionar un barbero.");
        if (!barbero.Activo)
            throw new ReglaNegocioException($"El barbero '{barbero.Nombre}' está inactivo.");

        if (servicio is null)
            throw new ReglaNegocioException("Debe seleccionar un servicio.");
        if (!servicio.Activo)
            throw new ReglaNegocioException($"El servicio '{servicio.Nombre}' está inactivo.");

        DateTime fechaHoraFin = fechaHoraInicio.AddMinutes(servicio.DuracionMinutos);

        ValidarHorarioSalon(fechaHoraInicio, fechaHoraFin);

        Cliente = cliente;
        ClienteId = cliente.Id;
        Barbero = barbero;
        BarberoId = barbero.Id;
        Servicio = servicio;
        ServicioId = servicio.Id;
        FechaHoraInicio = fechaHoraInicio;
        FechaHoraFin = fechaHoraFin;
        PrecioCobrado = servicio.Precio;
        Estado = EstadoCita.Pendiente;
    }

    private static void ValidarHorarioSalon(DateTime inicio, DateTime fin)
    {
        if (inicio.Date != fin.Date)
            throw new ReglaNegocioException("La cita debe iniciar y terminar el mismo día dentro del horario del salón.");

        if (inicio.TimeOfDay < HoraApertura || fin.TimeOfDay > HoraCierre)
            throw new ReglaNegocioException("La cita debe estar dentro del horario del salón (8:00 AM a 8:00 PM).");
    }

    /// <summary>
    /// Verifica si esta cita se cruza con otra franja horaria.
    /// Permite citas consecutivas exactas (por ejemplo 10:00-10:30 y 10:30-11:00).
    /// </summary>
    public bool SeSolapaCon(DateTime otroInicio, DateTime otroFin)
    {
        return FechaHoraInicio < otroFin && otroInicio < FechaHoraFin;
    }

    public void Iniciar()
    {
        if (Estado != EstadoCita.Pendiente)
            throw new ReglaNegocioException($"Solo se puede iniciar una cita en estado Pendiente (estado actual: {Estado}).");

        Estado = EstadoCita.EnAtencion;
    }

    public void Completar()
    {
        if (Estado != EstadoCita.EnAtencion)
            throw new ReglaNegocioException($"Solo se puede completar una cita que esté En Atención (estado actual: {Estado}).");

        Estado = EstadoCita.Completada;
    }

    public void Cancelar()
    {
        if (Estado == EstadoCita.Completada)
            throw new ReglaNegocioException("No se puede cancelar una cita que ya fue completada.");

        if (Estado == EstadoCita.Cancelada)
            throw new ReglaNegocioException("La cita ya se encuentra cancelada.");

        Estado = EstadoCita.Cancelada;
    }

    public string ClienteNombre => Cliente?.Nombre ?? $"Cliente #{ClienteId}";
    public string BarberoNombre => Barbero?.Nombre ?? $"Barbero #{BarberoId}";
    public string ServicioNombre => Servicio?.Nombre ?? $"Servicio #{ServicioId}";
    public string HorarioTexto => $"{FechaHoraInicio:dd/MM/yyyy HH:mm} - {FechaHoraFin:HH:mm}";
    public string EstadoTexto => Estado switch
    {
        EstadoCita.Pendiente => "Pendiente",
        EstadoCita.EnAtencion => "En Atención",
        EstadoCita.Completada => "Completada",
        EstadoCita.Cancelada => "Cancelada",
        _ => Estado.ToString()
    };
}
