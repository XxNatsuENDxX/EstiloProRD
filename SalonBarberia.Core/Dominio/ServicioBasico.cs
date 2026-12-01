namespace SalonBarberia.Core.Dominio;

/// <summary>
/// Servicio estándar (corte, barba, lavado simple) que no descuenta insumos del inventario.
/// </summary>
public class ServicioBasico : Servicio
{
    protected ServicioBasico()
    {
    }

    public ServicioBasico(string nombre, decimal precio, int duracionMinutos)
        : base(nombre, precio, duracionMinutos)
    {
    }

    public override string TipoDescripcion => "Básico";

    public override decimal CalcularComision(decimal montoCobrado, decimal porcentajeBarbero)
    {
        if (montoCobrado < 0)
            throw new ReglaNegocioException("El monto cobrado no puede ser negativo.");

        if (porcentajeBarbero < 0 || porcentajeBarbero > 100)
            throw new ReglaNegocioException("El porcentaje de comisión debe estar entre 0 y 100.");

        return Math.Round(montoCobrado * (porcentajeBarbero / 100m), 2, MidpointRounding.AwayFromZero);
    }
}
