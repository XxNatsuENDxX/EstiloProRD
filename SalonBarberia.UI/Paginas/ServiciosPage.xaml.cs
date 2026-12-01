using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using SalonBarberia.Core.Datos;
using SalonBarberia.Core.Dominio;
using SalonBarberia.Core.Logica;

namespace SalonBarberia.UI.Paginas;

public sealed partial class ServiciosPage : Page
{
    private int? _servicioEditandoId;

    public ServiciosPage()
    {
        InitializeComponent();
        CboTipo.ItemsSource = new[] { "Servicio Básico", "Servicio Técnico" };
        CboTipo.SelectedIndex = 0;
        Loaded += (_, _) => CargarDatos();
    }

    private void CargarDatos()
    {
        try
        {
            using var db = new SalonDbContext();
            var service = new CatalogoService(db);
            CboInsumo.ItemsSource = service.ListarInsumos();
            if (CboInsumo.Items.Count > 0 && CboInsumo.SelectedIndex < 0)
                CboInsumo.SelectedIndex = 0;

            LstServicios.ItemsSource = service.ListarServicios();
        }
        catch (Exception ex)
        {
            _ = DialogoHelper.MostrarAsync(this, "Error", ex.Message);
        }
    }

    private void CboTipo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (PanelTecnico is null) return;
        PanelTecnico.Visibility = CboTipo.SelectedIndex == 1 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void LimpiarFormulario()
    {
        _servicioEditandoId = null;
        CboTipo.IsEnabled = true;
        CboTipo.SelectedIndex = 0;
        TxtNombre.Text = string.Empty;
        NumPrecio.Value = 500;
        NumDuracion.Value = 30;
        NumCantidadInsumo.Value = 1;
        LstServicios.SelectedItem = null;
    }

    private void BtnNuevo_Click(object sender, RoutedEventArgs e) => LimpiarFormulario();

    private void LstServicios_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (LstServicios.SelectedItem is not Servicio servicio)
            return;

        _servicioEditandoId = servicio.Id;
        CboTipo.IsEnabled = false;
        TxtNombre.Text = servicio.Nombre;
        NumPrecio.Value = (double)servicio.Precio;
        NumDuracion.Value = servicio.DuracionMinutos;

        if (servicio is ServicioTecnico tecnico)
        {
            CboTipo.SelectedIndex = 1;
            NumCantidadInsumo.Value = tecnico.CantidadInsumo;
            if (CboInsumo.ItemsSource is List<Insumo> insumos)
            {
                CboInsumo.SelectedItem = insumos.FirstOrDefault(i => i.Id == tecnico.InsumoId);
            }
        }
        else
        {
            CboTipo.SelectedIndex = 0;
        }
    }

    private async void BtnGuardar_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            decimal precio = double.IsNaN(NumPrecio.Value) ? 0m : (decimal)NumPrecio.Value;
            int duracion = double.IsNaN(NumDuracion.Value) ? 0 : (int)NumDuracion.Value;
            bool esTecnico = CboTipo.SelectedIndex == 1;

            using var db = new SalonDbContext();
            var service = new CatalogoService(db);

            if (esTecnico)
            {
                if (CboInsumo.SelectedItem is not Insumo insumo)
                {
                    await DialogoHelper.MostrarAsync(this, "Validación", "Seleccione un insumo para el servicio técnico.");
                    return;
                }

                int cantidad = double.IsNaN(NumCantidadInsumo.Value) ? 0 : (int)NumCantidadInsumo.Value;

                if (_servicioEditandoId.HasValue)
                    service.ActualizarServicioTecnico(_servicioEditandoId.Value, TxtNombre.Text, precio, duracion, insumo.Id, cantidad);
                else
                    service.CrearServicioTecnico(TxtNombre.Text, precio, duracion, insumo.Id, cantidad);
            }
            else
            {
                if (_servicioEditandoId.HasValue)
                    service.ActualizarServicioBasico(_servicioEditandoId.Value, TxtNombre.Text, precio, duracion);
                else
                    service.CrearServicioBasico(TxtNombre.Text, precio, duracion);
            }

            LimpiarFormulario();
            CargarDatos();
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
        if (!_servicioEditandoId.HasValue)
        {
            await DialogoHelper.MostrarAsync(this, "Selección requerida", "Seleccione un servicio de la lista.");
            return;
        }

        try
        {
            using var db = new SalonDbContext();
            new CatalogoService(db).DesactivarServicio(_servicioEditandoId.Value);
            LimpiarFormulario();
            CargarDatos();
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
