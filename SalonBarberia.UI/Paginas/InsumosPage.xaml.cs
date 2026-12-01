using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using SalonBarberia.Core.Datos;
using SalonBarberia.Core.Dominio;
using SalonBarberia.Core.Logica;

namespace SalonBarberia.UI.Paginas;

public sealed partial class InsumosPage : Page
{
    private int? _insumoEditandoId;

    public InsumosPage()
    {
        InitializeComponent();
        Loaded += (_, _) => CargarInsumos();
    }

    private void CargarInsumos()
    {
        try
        {
            using var db = new SalonDbContext();
            LstInsumos.ItemsSource = new CatalogoService(db)
                .ListarInsumos(TxtBuscar.Text, ChkStockBajo.IsChecked == true);
        }
        catch (Exception ex)
        {
            _ = DialogoHelper.MostrarAsync(this, "Error", ex.Message);
        }
    }

    private void LimpiarFormulario()
    {
        _insumoEditandoId = null;
        NumStockInicial.IsEnabled = true;
        TxtNombre.Text = string.Empty;
        NumStockInicial.Value = 5;
        NumStockMinimo.Value = 2;
        NumCosto.Value = 250;
        LstInsumos.SelectedItem = null;
    }

    private void BtnNuevo_Click(object sender, RoutedEventArgs e) => LimpiarFormulario();

    private void BtnBuscar_Click(object sender, RoutedEventArgs e) => CargarInsumos();

    private void ChkStockBajo_Changed(object sender, RoutedEventArgs e) => CargarInsumos();

    private void LstInsumos_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (LstInsumos.SelectedItem is Insumo insumo)
        {
            _insumoEditandoId = insumo.Id;
            NumStockInicial.IsEnabled = false;
            TxtNombre.Text = insumo.Nombre;
            NumStockInicial.Value = insumo.Stock;
            NumStockMinimo.Value = insumo.StockMinimo;
            NumCosto.Value = (double)insumo.CostoUnitario;
        }
    }

    private async void BtnGuardar_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            int stockInicial = double.IsNaN(NumStockInicial.Value) ? 0 : (int)NumStockInicial.Value;
            int stockMinimo = double.IsNaN(NumStockMinimo.Value) ? 0 : (int)NumStockMinimo.Value;
            decimal costo = double.IsNaN(NumCosto.Value) ? 0m : (decimal)NumCosto.Value;

            using var db = new SalonDbContext();
            var service = new CatalogoService(db);

            if (_insumoEditandoId.HasValue)
                service.ActualizarInsumo(_insumoEditandoId.Value, TxtNombre.Text, stockMinimo, costo);
            else
                service.CrearInsumo(TxtNombre.Text, stockInicial, stockMinimo, costo);

            LimpiarFormulario();
            CargarInsumos();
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

    private async void BtnReponer_Click(object sender, RoutedEventArgs e)
    {
        if (!_insumoEditandoId.HasValue)
        {
            await DialogoHelper.MostrarAsync(this, "Selección requerida", "Seleccione un insumo de la lista.");
            return;
        }

        try
        {
            int cantidad = double.IsNaN(NumReponer.Value) ? 0 : (int)NumReponer.Value;
            using var db = new SalonDbContext();
            new CatalogoService(db).ReponerInsumo(_insumoEditandoId.Value, cantidad);
            CargarInsumos();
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

    private async void BtnDesactivar_Click(object sender, RoutedEventArgs e)
    {
        if (!_insumoEditandoId.HasValue)
        {
            await DialogoHelper.MostrarAsync(this, "Selección requerida", "Seleccione un insumo de la lista.");
            return;
        }

        try
        {
            using var db = new SalonDbContext();
            new CatalogoService(db).DesactivarInsumo(_insumoEditandoId.Value);
            LimpiarFormulario();
            CargarInsumos();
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
