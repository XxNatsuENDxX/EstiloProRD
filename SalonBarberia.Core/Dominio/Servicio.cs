namespace SalonBarberia.Core.Dominio;

/// <summary>
/// Clase base abstracta para los servicios del salón.
/// Define el contrato polimórfico para costo de insumos y cálculo de comisión.
/// </summary>
public abstract class Servicio
{
    public int Id { get; private set; }
    public string Nombre { get; private set; } = string.Empty;
    public decimal Precio { get; private set; }
    public int DuracionMinutos { get; private set; }
    public bool Activo { get; private set; } = true;

    protected Servicio()
    {
    }

    protected Servicio(string nombre, decimal precio, int duracionMinutos)
    {
        ActualizarBase(nombre, precio, duracionMinutos);
        Activo = true;
    }

    public void ActualizarBase(string nombre, decimal precio, int duracionMinutos)
    {
        if (string.IsNullOrWhiteSpace(nombre))
            throw new ReglaNegocioException("El nombre del servicio es obligatorio.");

        if (precio <= 0)
            throw new ReglaNegocioException("El precio del servicio debe ser mayor que cero.");

        if (duracionMinutos <= 0 || duracionMinutos > 480)
            throw new ReglaNegocioException("La duración del servicio debe estar entre 1 y 480 minutos.");

        Nombre = nombre.Trim();
        Precio = Math.Round(precio, 2, MidpointRounding.AwayFromZero);
        DuracionMinutos = duracionMinutos;
    }

    public abstract string TipoDescripcion { get; }

    /// <summary>
    /// Por defecto un servicio no consume insumos; las subclases técnicas lo sobrescriben.
    /// </summary>
    public virtual decimal CalcularCostoInsumo() => 0m;

    /// <summary>
    /// Calcula de forma polimórfica la comisión correspondiente al barbero usando un monto cobrado dado.
    /// </summary>
    public abstract decimal CalcularComision(decimal montoCobrado, decimal porcentajeBarbero);

    /// <summary>
    /// Sobrecarga práctica que utiliza el precio actual del servicio.
    /// </summary>
    public decimal CalcularComision(decimal porcentajeBarbero) => CalcularComision(Precio, porcentajeBarbero);

    public void Desactivar() => Activo = false;

    public void Reactivar() => Activo = true;

    public string ResumenTexto => $"{Nombre} ({TipoDescripcion}) — RD${Precio:N2} · {DuracionMinutos} min";

    public override string ToString() => $"{Nombre} (RD${Precio:N2})";
}
