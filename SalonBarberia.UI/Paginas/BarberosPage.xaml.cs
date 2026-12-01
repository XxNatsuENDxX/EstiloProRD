using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using SalonBarberia.Core.Datos;
using SalonBarberia.Core.Dominio;
using SalonBarberia.Core.Logica;

namespace SalonBarberia.UI.Paginas;

public sealed partial class BarberosPage : Page
{
    private int? _barberoEditandoId;

    public BarberosPage()
    {
        InitializeComponent();
        Loaded += (_, _) => CargarBarberos();
    }

    private void CargarBarberos()
    {
        try
        {
            using var db = new SalonDbContext();
            LstBarberos.ItemsSource = new CatalogoService(db).ListarBarberos();
        }
        catch (Exception ex)
        {
            _ = DialogoHelper.MostrarAsync(this, "Error", ex.Message);
        }
    }

    private void LimpiarFormulario()
    {
        _barberoEditandoId = null;
        TxtNombre.Text = string.Empty;
        TxtEspecialidad.Text = string.Empty;
        NumPorcentaje.Value = 45;
        LstBarberos.SelectedItem = null;
    }

    private void BtnNuevo_Click(object sender, RoutedEventArgs e) => LimpiarFormulario();

    private void LstBarberos_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (LstBarberos.SelectedItem is Barbero barbero)
        {
            _barberoEditandoId = barbero.Id;
            TxtNombre.Text = barbero.Nombre;
            TxtEspecialidad.Text = barbero.Especialidad;
            NumPorcentaje.Value = (double)barbero.PorcentajeComision;
        }
    }

    private async void BtnGuardar_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            decimal porcentaje = double.IsNaN(NumPorcentaje.Value) ? 0m : (decimal)NumPorcentaje.Value;

            using var db = new SalonDbContext();
            var service = new CatalogoService(db);

            if (_barberoEditandoId.HasValue)
                service.ActualizarBarbero(_barberoEditandoId.Value, TxtNombre.Text, TxtEspecialidad.Text, porcentaje);
            else
                service.CrearBarbero(TxtNombre.Text, TxtEspecialidad.Text, porcentaje);

            LimpiarFormulario();
            CargarBarberos();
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
        if (!_barberoEditandoId.HasValue)
        {
            await DialogoHelper.MostrarAsync(this, "Selección requerida", "Seleccione un barbero de la lista.");
            return;
        }

        try
        {
            using var db = new SalonDbContext();
            new CatalogoService(db).DesactivarBarbero(_barberoEditandoId.Value);
            LimpiarFormulario();
            CargarBarberos();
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
