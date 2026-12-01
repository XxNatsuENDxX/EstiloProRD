using Microsoft.EntityFrameworkCore;
using SalonBarberia.Core.Datos;
using SalonBarberia.Core.Dominio;

namespace SalonBarberia.Core.Logica;

/// <summary>
/// Resumen de ingresos y comisiones por barbero para reportes.
/// </summary>
public class ResumenBarbero
{
    public int BarberoId { get; set; }
    public string NombreBarbero { get; set; } = string.Empty;
    public int CantidadCitas { get; set; }
    public decimal TotalIngresos { get; set; }
    public decimal TotalCostoInsumos { get; set; }
    public decimal TotalComisiones { get; set; }
    public decimal ComisionesPendientes { get; set; }
    public decimal ComisionesPagadas { get; set; }

    public string ResumenTexto =>
        $"{NombreBarbero} | Citas: {CantidadCitas} | Ingresos: RD${TotalIngresos:N2} | " +
        $"Insumos: RD${TotalCostoInsumos:N2} | Comisiones: RD${TotalComisiones:N2} " +
        $"(Pend: RD${ComisionesPendientes:N2} / Pag: RD${ComisionesPagadas:N2})";
}

/// <summary>
/// Consultas de comisiones, liquidación y reportes agregados.
/// </summary>
public class ReporteService
{
    private readonly SalonDbContext _db;

    public ReporteService(SalonDbContext db)
    {
        _db = db;
    }

    public List<Comision> ListarComisiones(int? barberoId = null, EstadoComision? estado = null)
    {
        var query = _db.Comisiones
            .Include(c => c.Barbero)
            .Include(c => c.Cita)
            .AsQueryable();

        if (barberoId.HasValue && barberoId.Value > 0)
            query = query.Where(c => c.BarberoId == barberoId.Value);

        if (estado.HasValue)
            query = query.Where(c => c.Estado == estado.Value);

        return query.OrderByDescending(c => c.Fecha).ToList();
    }

    public void PagarComision(int comisionId)
    {
        var comision = _db.Comisiones.Find(comisionId)
            ?? throw new ReglaNegocioException("No se encontró el registro de comisión.");

        comision.MarcarComoPagada();
        _db.SaveChanges();
    }

    public List<ResumenBarbero> ObtenerResumenPorBarbero(DateTime desde, DateTime hasta)
    {
        if (hasta.Date < desde.Date)
            throw new ReglaNegocioException("La fecha final no puede ser menor que la fecha inicial.");

        DateTime inicio = desde.Date;
        DateTime finExclusivo = hasta.Date.AddDays(1);

        var comisiones = _db.Comisiones
            .Include(c => c.Barbero)
            .Where(c => c.Fecha >= inicio && c.Fecha < finExclusivo)
            .ToList();

        return comisiones
            .GroupBy(c => new { c.BarberoId, Nombre = c.Barbero?.Nombre ?? $"Barbero #{c.BarberoId}" })
            .Select(g => new ResumenBarbero
            {
                BarberoId = g.Key.BarberoId,
                NombreBarbero = g.Key.Nombre,
                CantidadCitas = g.Count(),
                TotalIngresos = g.Sum(x => x.MontoServicio),
                TotalCostoInsumos = g.Sum(x => x.CostoInsumo),
                TotalComisiones = g.Sum(x => x.MontoComision),
                ComisionesPendientes = g.Where(x => x.Estado == EstadoComision.Pendiente).Sum(x => x.MontoComision),
                ComisionesPagadas = g.Where(x => x.Estado == EstadoComision.Pagada).Sum(x => x.MontoComision)
            })
            .OrderByDescending(r => r.TotalIngresos)
            .ToList();
    }

    public List<Insumo> ObtenerInsumosBajoStock()
    {
        return _db.Insumos
            .Where(i => i.Activo && i.Stock <= i.StockMinimo)
            .OrderBy(i => i.Stock)
            .ToList();
    }
}
