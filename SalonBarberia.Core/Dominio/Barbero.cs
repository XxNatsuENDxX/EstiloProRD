namespace SalonBarberia.Core.Dominio;

/// <summary>
/// Representa a un barbero o estilista que atiende citas y devenga comisiones.
/// </summary>
public class Barbero
{
    public int Id { get; private set; }
    public string Nombre { get; private set; } = string.Empty;
    public string Especialidad { get; private set; } = string.Empty;
    public decimal PorcentajeComision { get; private set; }
    public bool Activo { get; private set; } = true;

    protected Barbero()
    {
    }

    public Barbero(string nombre, string especialidad, decimal porcentajeComision)
    {
        Actualizar(nombre, especialidad, porcentajeComision);
        Activo = true;
    }

    public void Actualizar(string nombre, string especialidad, decimal porcentajeComision)
    {
        if (string.IsNullOrWhiteSpace(nombre))
            throw new ReglaNegocioException("El nombre del barbero es obligatorio.");

        if (string.IsNullOrWhiteSpace(especialidad))
            throw new ReglaNegocioException("La especialidad del barbero es obligatoria.");

        if (porcentajeComision <= 0 || porcentajeComision > 100)
            throw new ReglaNegocioException("El porcentaje de comisión debe ser mayor que 0 y menor o igual a 100.");

        Nombre = nombre.Trim();
        Especialidad = especialidad.Trim();
        PorcentajeComision = Math.Round(porcentajeComision, 2, MidpointRounding.AwayFromZero);
    }

    public void Desactivar() => Activo = false;

    public void Reactivar() => Activo = true;

    public string ResumenTexto => $"{Nombre} — {Especialidad} ({PorcentajeComision:0.##}%)";

    public override string ToString() => Nombre;
}
