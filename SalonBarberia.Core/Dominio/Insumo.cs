namespace SalonBarberia.Core.Dominio;

/// <summary>
/// Representa un producto o material consumible en servicios técnicos.
/// Protege el stock mediante encapsulación para impedir inventario negativo.
/// </summary>
public class Insumo
{
    public int Id { get; private set; }
    public string Nombre { get; private set; } = string.Empty;
    public int Stock { get; private set; }
    public int StockMinimo { get; private set; }
    public decimal CostoUnitario { get; private set; }
    public bool Activo { get; private set; } = true;

    protected Insumo()
    {
    }

    public Insumo(string nombre, int stockInicial, int stockMinimo, decimal costoUnitario)
    {
        if (stockInicial < 0)
            throw new ReglaNegocioException("El stock inicial no puede ser negativo.");

        ActualizarDatos(nombre, stockMinimo, costoUnitario);
        Stock = stockInicial;
        Activo = true;
    }

    public void ActualizarDatos(string nombre, int stockMinimo, decimal costoUnitario)
    {
        if (string.IsNullOrWhiteSpace(nombre))
            throw new ReglaNegocioException("El nombre del insumo es obligatorio.");

        if (stockMinimo < 0)
            throw new ReglaNegocioException("El stock mínimo no puede ser negativo.");

        if (costoUnitario < 0)
            throw new ReglaNegocioException("El costo unitario no puede ser negativo.");

        Nombre = nombre.Trim();
        StockMinimo = stockMinimo;
        CostoUnitario = Math.Round(costoUnitario, 2, MidpointRounding.AwayFromZero);
    }

    public bool TieneStock(int cantidad) => cantidad > 0 && Stock >= cantidad;

    public bool EstaBajoStockMinimo() => Activo && Stock <= StockMinimo;

    public void Descontar(int cantidad)
    {
        if (cantidad <= 0)
            throw new ReglaNegocioException("La cantidad a descontar debe ser mayor que cero.");

        if (Stock < cantidad)
            throw new ReglaNegocioException(
                $"Stock insuficiente para '{Nombre}'. Requerido: {cantidad}, Disponible: {Stock}.");

        Stock -= cantidad;
    }

    public void Reponer(int cantidad)
    {
        if (cantidad <= 0)
            throw new ReglaNegocioException("La cantidad a reponer debe ser mayor que cero.");

        Stock += cantidad;
    }

    public void Desactivar() => Activo = false;

    public void Reactivar() => Activo = true;

    public string EstadoStockTexto => EstaBajoStockMinimo() ? "STOCK BAJO" : "OK";

    public override string ToString() => $"{Nombre} (Disp: {Stock})";
}
