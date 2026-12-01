namespace SalonBarberia.Core.Dominio;

/// <summary>
/// Excepción controlada para informar violaciones de reglas de negocio o validaciones.
/// </summary>
public class ReglaNegocioException : Exception
{
    public ReglaNegocioException(string mensaje) : base(mensaje)
    {
    }
}
