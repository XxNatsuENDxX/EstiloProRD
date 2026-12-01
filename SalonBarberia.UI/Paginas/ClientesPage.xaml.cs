using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using SalonBarberia.Core.Datos;
using SalonBarberia.Core.Dominio;
using SalonBarberia.Core.Logica;

namespace SalonBarberia.UI.Paginas;

public sealed partial class ClientesPage : Page
{
    private int? _clienteEditandoId;

    public ClientesPage()
    {
        InitializeComponent();
        Loaded += (_, _) => CargarClientes();
    }

    private void CargarClientes()
    {
        try
        {
            using var db = new SalonDbContext();
            var service = new CatalogoService(db);
            LstClientes.ItemsSource = service.ListarClientes(TxtBuscar.Text, ChkInactivos.IsChecked == true);
        }
        catch (Exception ex)
        {
            _ = DialogoHelper.MostrarAsync(this, "Error", ex.Message);
        }
    }

    private void LimpiarFormulario()
    {
        _clienteEditandoId = null;
        TxtNombre.Text = string.Empty;
        TxtTelefono.Text = string.Empty;
        LstClientes.SelectedItem = null;
    }

    private void BtnNuevo_Click(object sender, RoutedEventArgs e) => LimpiarFormulario();

    private void BtnBuscar_Click(object sender, RoutedEventArgs e) => CargarClientes();

    private void ChkInactivos_Changed(object sender, RoutedEventArgs e) => CargarClientes();

    private void LstClientes_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (LstClientes.SelectedItem is Cliente cliente)
        {
            _clienteEditandoId = cliente.Id;
            TxtNombre.Text = cliente.Nombre;
            TxtTelefono.Text = cliente.Telefono;
        }
    }

    private async void BtnGuardar_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            using var db = new SalonDbContext();
            var service = new CatalogoService(db);

            if (_clienteEditandoId.HasValue)
            {
                service.ActualizarCliente(_clienteEditandoId.Value, TxtNombre.Text, TxtTelefono.Text);
            }
            else
            {
                service.CrearCliente(TxtNombre.Text, TxtTelefono.Text);
            }

            LimpiarFormulario();
            CargarClientes();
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

    private async void BtnDesactivar_Click(object sender, RoutedEventArgs e)
    {
        if (!_clienteEditandoId.HasValue)
        {
            await DialogoHelper.MostrarAsync(this, "Selección requerida", "Seleccione un cliente de la lista.");
            return;
        }

        try
        {
            using var db = new SalonDbContext();
            new CatalogoService(db).DesactivarCliente(_clienteEditandoId.Value);
            LimpiarFormulario();
            CargarClientes();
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
