namespace SalonBarberia.Core.Dominio;

/// <summary>
/// Estados permitidos para el ciclo de vida de una cita.
/// </summary>
public enum EstadoCita
{
    Pendiente = 0,
    EnAtencion = 1,
    Completada = 2,
    Cancelada = 3
}
