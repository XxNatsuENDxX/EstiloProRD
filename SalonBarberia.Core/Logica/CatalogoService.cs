using Microsoft.EntityFrameworkCore;
using SalonBarberia.Core.Datos;
using SalonBarberia.Core.Dominio;

namespace SalonBarberia.Core.Logica;

/// <summary>
/// Operaciones CRUD, búsqueda y desactivación lógica para Clientes, Barberos, Insumos y Servicios.
/// </summary>
public class CatalogoService
{
    private readonly SalonDbContext _db;

    public CatalogoService(SalonDbContext db)
    {
        _db = db;
    }

    // ==================== CLIENTES ====================

    public List<Cliente> ListarClientes(string? filtro = null, bool incluirInactivos = false)
    {
        var query = _db.Clientes.AsQueryable();

        if (!incluirInactivos)
            query = query.Where(c => c.Activo);

        if (!string.IsNullOrWhiteSpace(filtro))
        {
            string texto = filtro.Trim();
            query = query.Where(c => c.Nombre.Contains(texto) || c.Telefono.Contains(texto));
        }

        return query.OrderBy(c => c.Nombre).ToList();
    }

    public Cliente CrearCliente(string nombre, string telefono)
    {
        var cliente = new Cliente(nombre, telefono);
        _db.Clientes.Add(cliente);
        _db.SaveChanges();
        return cliente;
    }

    public void ActualizarCliente(int id, string nombre, string telefono)
    {
        var cliente = _db.Clientes.Find(id)
            ?? throw new ReglaNegocioException("No se encontró el cliente seleccionado.");

        cliente.Actualizar(nombre, telefono);
        _db.SaveChanges();
    }

    public void DesactivarCliente(int id)
    {
        var cliente = _db.Clientes.Find(id)
            ?? throw new ReglaNegocioException("No se encontró el cliente seleccionado.");

        cliente.Desactivar();
        _db.SaveChanges();
    }

    // ==================== BARBEROS ====================

    public List<Barbero> ListarBarberos(bool incluirInactivos = false)
    {
        var query = _db.Barberos.AsQueryable();

        if (!incluirInactivos)
            query = query.Where(b => b.Activo);

        return query.OrderBy(b => b.Nombre).ToList();
    }

    public Barbero CrearBarbero(string nombre, string especialidad, decimal porcentajeComision)
    {
        var barbero = new Barbero(nombre, especialidad, porcentajeComision);
        _db.Barberos.Add(barbero);
        _db.SaveChanges();
        return barbero;
    }

    public void ActualizarBarbero(int id, string nombre, string especialidad, decimal porcentajeComision)
    {
        var barbero = _db.Barberos.Find(id)
            ?? throw new ReglaNegocioException("No se encontró el barbero seleccionado.");

        barbero.Actualizar(nombre, especialidad, porcentajeComision);
        _db.SaveChanges();
    }

    public void DesactivarBarbero(int id)
    {
        var barbero = _db.Barberos.Find(id)
            ?? throw new ReglaNegocioException("No se encontró el barbero seleccionado.");

        bool tieneCitasActivas = _db.Citas.Any(c =>
            c.BarberoId == id &&
            (c.Estado == EstadoCita.Pendiente || c.Estado == EstadoCita.EnAtencion));

        if (tieneCitasActivas)
            throw new ReglaNegocioException(
                "No se puede desactivar el barbero porque tiene citas pendientes o en atención.");

        barbero.Desactivar();
        _db.SaveChanges();
    }

    // ==================== INSUMOS ====================

    public List<Insumo> ListarInsumos(string? filtro = null, bool soloStockBajo = false, bool incluirInactivos = false)
    {
        var query = _db.Insumos.AsQueryable();

        if (!incluirInactivos)
            query = query.Where(i => i.Activo);

        if (!string.IsNullOrWhiteSpace(filtro))
        {
            string texto = filtro.Trim();
            query = query.Where(i => i.Nombre.Contains(texto));
        }

        if (soloStockBajo)
            query = query.Where(i => i.Activo && i.Stock <= i.StockMinimo);

        return query.OrderBy(i => i.Nombre).ToList();
    }

    public Insumo CrearInsumo(string nombre, int stockInicial, int stockMinimo, decimal costoUnitario)
    {
        string nombreLimpio = nombre?.Trim() ?? string.Empty;
        if (_db.Insumos.Any(i => i.Nombre == nombreLimpio))
            throw new ReglaNegocioException($"Ya existe un insumo llamado '{nombreLimpio}'.");

        var insumo = new Insumo(nombreLimpio, stockInicial, stockMinimo, costoUnitario);
        _db.Insumos.Add(insumo);
        _db.SaveChanges();
        return insumo;
    }

    public void ActualizarInsumo(int id, string nombre, int stockMinimo, decimal costoUnitario)
    {
        var insumo = _db.Insumos.Find(id)
            ?? throw new ReglaNegocioException("No se encontró el insumo seleccionado.");

        string nombreLimpio = nombre?.Trim() ?? string.Empty;
        if (_db.Insumos.Any(i => i.Id != id && i.Nombre == nombreLimpio))
            throw new ReglaNegocioException($"Ya existe otro insumo llamado '{nombreLimpio}'.");

        insumo.ActualizarDatos(nombreLimpio, stockMinimo, costoUnitario);
        _db.SaveChanges();
    }

    public void ReponerInsumo(int id, int cantidad)
    {
        var insumo = _db.Insumos.Find(id)
            ?? throw new ReglaNegocioException("No se encontró el insumo seleccionado.");

        if (!insumo.Activo)
            throw new ReglaNegocioException("No se puede reponer stock de un insumo inactivo.");

        insumo.Reponer(cantidad);
        _db.SaveChanges();
    }

    public void DesactivarInsumo(int id)
    {
        var insumo = _db.Insumos.Find(id)
            ?? throw new ReglaNegocioException("No se encontró el insumo seleccionado.");

        insumo.Desactivar();
        _db.SaveChanges();
    }

    // ==================== SERVICIOS ====================

    public List<Servicio> ListarServicios(bool incluirInactivos = false)
    {
        var query = _db.Servicios.AsQueryable();

        if (!incluirInactivos)
            query = query.Where(s => s.Activo);

        var lista = query.OrderBy(s => s.Nombre).ToList();

        // Cargar referencia de Insumo para los servicios técnicos de forma simple
        var insumosPorId = _db.Insumos.ToDictionary(i => i.Id);
        foreach (var servicio in lista)
        {
            if (servicio is ServicioTecnico tecnico && insumosPorId.TryGetValue(tecnico.InsumoId, out var insumo))
            {
                tecnico.Insumo = insumo;
            }
        }

        return lista;
    }

    public ServicioBasico CrearServicioBasico(string nombre, decimal precio, int duracionMinutos)
    {
        string nombreLimpio = nombre?.Trim() ?? string.Empty;
        if (_db.Servicios.Any(s => s.Nombre == nombreLimpio))
            throw new ReglaNegocioException($"Ya existe un servicio llamado '{nombreLimpio}'.");

        var servicio = new ServicioBasico(nombreLimpio, precio, duracionMinutos);
        _db.Servicios.Add(servicio);
        _db.SaveChanges();
        return servicio;
    }

    public ServicioTecnico CrearServicioTecnico(
        string nombre, decimal precio, int duracionMinutos, int insumoId, int cantidadInsumo)
    {
        string nombreLimpio = nombre?.Trim() ?? string.Empty;
        if (_db.Servicios.Any(s => s.Nombre == nombreLimpio))
            throw new ReglaNegocioException($"Ya existe un servicio llamado '{nombreLimpio}'.");

        var insumo = _db.Insumos.Find(insumoId)
            ?? throw new ReglaNegocioException("Debe seleccionar un insumo válido.");

        var servicio = new ServicioTecnico(nombreLimpio, precio, duracionMinutos, insumo, cantidadInsumo);
        _db.Servicios.Add(servicio);
        _db.SaveChanges();
        return servicio;
    }

    public void ActualizarServicioBasico(int id, string nombre, decimal precio, int duracionMinutos)
    {
        var servicio = _db.Servicios.Find(id) as ServicioBasico
            ?? throw new ReglaNegocioException("No se encontró el servicio básico seleccionado.");

        string nombreLimpio = nombre?.Trim() ?? string.Empty;
        if (_db.Servicios.Any(s => s.Id != id && s.Nombre == nombreLimpio))
            throw new ReglaNegocioException($"Ya existe otro servicio llamado '{nombreLimpio}'.");

        servicio.ActualizarBase(nombreLimpio, precio, duracionMinutos);
        _db.SaveChanges();
    }

    public void ActualizarServicioTecnico(
        int id, string nombre, decimal precio, int duracionMinutos, int insumoId, int cantidadInsumo)
    {
        var servicio = _db.Servicios.Find(id) as ServicioTecnico
            ?? throw new ReglaNegocioException("No se encontró el servicio técnico seleccionado.");

        string nombreLimpio = nombre?.Trim() ?? string.Empty;
        if (_db.Servicios.Any(s => s.Id != id && s.Nombre == nombreLimpio))
            throw new ReglaNegocioException($"Ya existe otro servicio llamado '{nombreLimpio}'.");

        var insumo = _db.Insumos.Find(insumoId)
            ?? throw new ReglaNegocioException("Debe seleccionar un insumo válido.");

        servicio.ActualizarTecnico(nombreLimpio, precio, duracionMinutos, insumo, cantidadInsumo);
        _db.SaveChanges();
    }

    public void DesactivarServicio(int id)
    {
        var servicio = _db.Servicios.Find(id)
            ?? throw new ReglaNegocioException("No se encontró el servicio seleccionado.");

        servicio.Desactivar();
        _db.SaveChanges();
    }
}
