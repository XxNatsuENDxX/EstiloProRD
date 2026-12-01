namespace SalonBarberia.Core.Dominio;

/// <summary>
/// Representa a un cliente del salón o barbería.
/// </summary>
public class Cliente
{
    public int Id { get; private set; }
    public string Nombre { get; private set; } = string.Empty;
    public string Telefono { get; private set; } = string.Empty;
    public bool Activo { get; private set; } = true;

    // Constructor vacío requerido por Entity Framework Core
    protected Cliente()
    {
    }

    public Cliente(string nombre, string telefono)
    {
        Actualizar(nombre, telefono);
        Activo = true;
    }

    public void Actualizar(string nombre, string telefono)
    {
        if (string.IsNullOrWhiteSpace(nombre))
            throw new ReglaNegocioException("El nombre del cliente es obligatorio.");

        if (string.IsNullOrWhiteSpace(telefono))
            throw new ReglaNegocioException("El teléfono del cliente es obligatorio.");

        Nombre = nombre.Trim();
        Telefono = telefono.Trim();
    }

    public void Desactivar() => Activo = false;

    public void Reactivar() => Activo = true;

    public string EstadoTexto => Activo ? "Activo" : "Inactivo";

    public override string ToString() => $"{Nombre} ({Telefono})";
}
