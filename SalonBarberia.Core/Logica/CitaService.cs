using Microsoft.EntityFrameworkCore;
using SalonBarberia.Core.Datos;
using SalonBarberia.Core.Dominio;

namespace SalonBarberia.Core.Logica;

/// <summary>
/// Gestiona el agendamiento, filtrado, ciclo de vida y cierre transaccional de citas.
/// </summary>
public class CitaService
{
    private readonly SalonDbContext _db;

    public CitaService(SalonDbContext db)
    {
        _db = db;
    }

    public List<Cita> ListarCitas(DateTime? fecha = null, int? barberoId = null, EstadoCita? estado = null)
    {
        var query = _db.Citas
            .Include(c => c.Cliente)
            .Include(c => c.Barbero)
            .Include(c => c.Servicio)
            .AsQueryable();

        if (fecha.HasValue)
        {
            DateTime inicioDia = fecha.Value.Date;
            DateTime finDia = inicioDia.AddDays(1);
            query = query.Where(c => c.FechaHoraInicio >= inicioDia && c.FechaHoraInicio < finDia);
        }

        if (barberoId.HasValue && barberoId.Value > 0)
            query = query.Where(c => c.BarberoId == barberoId.Value);

        if (estado.HasValue)
            query = query.Where(c => c.Estado == estado.Value);

        return query.OrderBy(c => c.FechaHoraInicio).ToList();
    }

    /// <summary>
    /// Agenda una cita validando entidades activas, horario laboral y cero solapamientos (RN-01).
    /// </summary>
    public Cita AgendarCita(int clienteId, int barberoId, int servicioId, DateTime fechaHoraInicio)
    {
        var cliente = _db.Clientes.Find(clienteId)
            ?? throw new ReglaNegocioException("El cliente seleccionado no existe.");

        var barbero = _db.Barberos.Find(barberoId)
            ?? throw new ReglaNegocioException("El barbero seleccionado no existe.");

        var servicio = _db.Servicios.Find(servicioId)
            ?? throw new ReglaNegocioException("El servicio seleccionado no existe.");

        var nuevaCita = new Cita(cliente, barbero, servicio, fechaHoraInicio);

        DateTime inicioDia = fechaHoraInicio.Date;
        DateTime finDia = inicioDia.AddDays(1);

        var citasDelDia = _db.Citas
            .Where(c => c.BarberoId == barberoId
                     && c.FechaHoraInicio >= inicioDia
                     && c.FechaHoraInicio < finDia
                     && (c.Estado == EstadoCita.Pendiente || c.Estado == EstadoCita.EnAtencion))
            .ToList();

        foreach (var existente in citasDelDia)
        {
            if (existente.SeSolapaCon(nuevaCita.FechaHoraInicio, nuevaCita.FechaHoraFin))
            {
                throw new ReglaNegocioException(
                    $"El barbero '{barbero.Nombre}' ya tiene otra cita de {existente.FechaHoraInicio:HH:mm} a {existente.FechaHoraFin:HH:mm}.");
            }
        }

        _db.Citas.Add(nuevaCita);
        _db.SaveChanges();
        return nuevaCita;
    }

    public void IniciarCita(int citaId)
    {
        var cita = _db.Citas.Find(citaId)
            ?? throw new ReglaNegocioException("No se encontró la cita seleccionada.");

        cita.Iniciar();
        _db.SaveChanges();
    }

    public void CancelarCita(int citaId)
    {
        var cita = _db.Citas.Find(citaId)
            ?? throw new ReglaNegocioException("No se encontró la cita seleccionada.");

        cita.Cancelar();
        _db.SaveChanges();
    }

    /// <summary>
    /// Operación transaccional principal (RN-02, RN-03, RN-04):
    /// Valida estado EnAtencion, verifica y descuenta insumo si aplica, cierra la cita y calcula la comisión.
    /// </summary>
    public Comision CompletarCita(int citaId)
    {
        using var transaccion = _db.Database.BeginTransaction();

        var cita = _db.Citas
            .Include(c => c.Barbero)
            .Include(c => c.Servicio)
            .FirstOrDefault(c => c.Id == citaId)
            ?? throw new ReglaNegocioException("No se encontró la cita seleccionada.");

        if (cita.Barbero is null || cita.Servicio is null)
            throw new ReglaNegocioException("La cita no tiene barbero o servicio válido.");

        if (cita.Estado != EstadoCita.EnAtencion)
            throw new ReglaNegocioException(
                $"La cita debe estar en estado 'En Atención' antes de completarse (actual: {cita.EstadoTexto}).");

        // Si el servicio es técnico, cargamos su insumo y descontamos stock
        if (cita.Servicio is ServicioTecnico servicioTecnico)
        {
            servicioTecnico.Insumo = _db.Insumos.Find(servicioTecnico.InsumoId)
                ?? throw new ReglaNegocioException("No se encontró el insumo asociado al servicio técnico.");

            servicioTecnico.Insumo.Descontar(servicioTecnico.CantidadInsumo);
        }

        // Cambia estado a Completada
        cita.Completar();

        // Ejecución polimórfica: usa PrecioCobrado histórico de la cita sin depender de cambios posteriores del catálogo
        decimal costoInsumo = cita.Servicio.CalcularCostoInsumo();
        decimal montoComision = cita.Servicio.CalcularComision(cita.PrecioCobrado, cita.Barbero.PorcentajeComision);

        var comision = new Comision(cita, costoInsumo, montoComision);
        _db.Comisiones.Add(comision);

        _db.SaveChanges();
        transaccion.Commit();

        return comision;
    }
}
