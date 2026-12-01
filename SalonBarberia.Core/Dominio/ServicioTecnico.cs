namespace SalonBarberia.Core.Dominio;

/// <summary>
/// Servicio técnico (tinte, keratina, tratamiento) que consume un insumo
/// y descuenta el costo de ese material antes de calcular la comisión del barbero.
/// </summary>
public class ServicioTecnico : Servicio
{
    public int InsumoId { get; private set; }
    public Insumo? Insumo { get; set; }
    public int CantidadInsumo { get; private set; }

    protected ServicioTecnico()
    {
    }

    public ServicioTecnico(string nombre, decimal precio, int duracionMinutos, Insumo insumo, int cantidadInsumo)
        : base(nombre, precio, duracionMinutos)
    {
        ActualizarTecnico(nombre, precio, duracionMinutos, insumo, cantidadInsumo);
    }

    public void ActualizarTecnico(string nombre, decimal precio, int duracionMinutos, Insumo insumo, int cantidadInsumo)
    {
        if (insumo is null)
            throw new ReglaNegocioException("Debe seleccionar un insumo para el servicio técnico.");

        if (!insumo.Activo)
            throw new ReglaNegocioException($"El insumo '{insumo.Nombre}' está desactivado.");

        if (cantidadInsumo <= 0)
            throw new ReglaNegocioException("La cantidad de insumo consumida debe ser mayor que cero.");

        ActualizarBase(nombre, precio, duracionMinutos);
        Insumo = insumo;
        InsumoId = insumo.Id;
        CantidadInsumo = cantidadInsumo;
    }

    public override string TipoDescripcion => "Técnico";

    public override decimal CalcularCostoInsumo()
    {
        if (Insumo is null)
            return 0m;

        return Math.Round(CantidadInsumo * Insumo.CostoUnitario, 2, MidpointRounding.AwayFromZero);
    }

    public override decimal CalcularComision(decimal montoCobrado, decimal porcentajeBarbero)
    {
        if (montoCobrado < 0)
            throw new ReglaNegocioException("El monto cobrado no puede ser negativo.");

        if (porcentajeBarbero < 0 || porcentajeBarbero > 100)
            throw new ReglaNegocioException("El porcentaje de comisión debe estar entre 0 y 100.");

        decimal baseNeta = Math.Max(0m, montoCobrado - CalcularCostoInsumo());
        return Math.Round(baseNeta * (porcentajeBarbero / 100m), 2, MidpointRounding.AwayFromZero);
    }
}
