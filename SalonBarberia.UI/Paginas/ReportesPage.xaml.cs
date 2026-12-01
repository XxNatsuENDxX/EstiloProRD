using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using SalonBarberia.Core.Datos;
using SalonBarberia.Core.Dominio;
using SalonBarberia.Core.Logica;

namespace SalonBarberia.UI.Paginas;

public sealed partial class ReportesPage : Page
{
    public ReportesPage()
    {
        InitializeComponent();
        CboEstadoComision.ItemsSource = new[] { "Todas", "Pendientes", "Pagadas" };
        CboEstadoComision.SelectedIndex = 0;
        DpDesde.Date = DateTimeOffset.Now.AddDays(-30);
        DpHasta.Date = DateTimeOffset.Now;

        Loaded += (_, _) => CargarTodo();
    }

    private void CargarTodo()
    {
        try
        {
            CargarComisiones();
            CargarResumen();
            CargarAlertasStock();
        }
        catch (Exception ex)
        {
            _ = DialogoHelper.MostrarAsync(this, "Error al cargar reportes", ex.Message);
        }
    }

    private void CargarComisiones()
    {
        EstadoComision? estado = CboEstadoComision.SelectedIndex switch
        {
            1 => EstadoComision.Pendiente,
            2 => EstadoComision.Pagada,
            _ => null
        };

        using var db = new SalonDbContext();
        LstComisiones.ItemsSource = new ReporteService(db).ListarComisiones(null, estado);
    }

    private void CargarResumen()
    {
        using var db = new SalonDbContext();
        LstResumen.ItemsSource = new ReporteService(db)
            .ObtenerResumenPorBarbero(DpDesde.Date.DateTime, DpHasta.Date.DateTime);
    }

    private void CargarAlertasStock()
    {
        using var db = new SalonDbContext();
        LstAlertasStock.ItemsSource = new ReporteService(db).ObtenerInsumosBajoStock();
    }

    private void BtnFiltrarComisiones_Click(object sender, RoutedEventArgs e) => CargarComisiones();

    private async void BtnResumen_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            CargarResumen();
        }
        catch (ReglaNegocioException ex)
        {
            await DialogoHelper.MostrarAsync(this, "Validación", ex.Message);
        }
        catch (Exception ex)
        {
            await DialogoHelper.MostrarAsync(this, "Error", ex.Message);
        }
    }

    private async void BtnPagarComision_Click(object sender, RoutedEventArgs e)
    {
        if (LstComisiones.SelectedItem is not Comision comision)
        {
            await DialogoHelper.MostrarAsync(this, "Selección requerida", "Seleccione una comisión de la lista.");
            return;
        }

        try
        {
            using var db = new SalonDbContext();
            new ReporteService(db).PagarComision(comision.Id);
            CargarComisiones();
            CargarResumen();
        }
        catch (ReglaNegocioException ex)
        {
            await DialogoHelper.MostrarAsync(this, "Regla de negocio", ex.Message);
        }
        catch (Exception ex)
        {
            await DialogoHelper.MostrarAsync(this, "Error", ex.Message);
        }
    }
}
