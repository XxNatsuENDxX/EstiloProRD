using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using SalonBarberia.Core.Datos;
using SalonBarberia.Core.Dominio;
using SalonBarberia.Core.Logica;

namespace SalonBarberia.UI.Paginas;

public sealed partial class CitasPage : Page
{
    private readonly List<Barbero> _filtroBarberos = new();

    public CitasPage()
    {
        InitializeComponent();
        DpFechaCita.Date = DateTimeOffset.Now;
        TpHoraCita.Time = new TimeSpan(10, 0, 0);
        DpFiltroFecha.Date = DateTimeOffset.Now;

        CboFiltroEstado.ItemsSource = new[] { "Todos", "Pendiente", "En Atención", "Completada", "Cancelada" };
        CboFiltroEstado.SelectedIndex = 0;

        Loaded += (_, _) => CargarTodo();
    }

    private void CargarTodo()
    {
        try
        {
            using var db = new SalonDbContext();
            var catalogo = new CatalogoService(db);

            CboCliente.ItemsSource = catalogo.ListarClientes();
            var barberos = catalogo.ListarBarberos();
            CboBarbero.ItemsSource = barberos;
            CboServicio.ItemsSource = catalogo.ListarServicios();

            if (CboCliente.Items.Count > 0 && CboCliente.SelectedIndex < 0) CboCliente.SelectedIndex = 0;
            if (CboBarbero.Items.Count > 0 && CboBarbero.SelectedIndex < 0) CboBarbero.SelectedIndex = 0;
            if (CboServicio.Items.Count > 0 && CboServicio.SelectedIndex < 0) CboServicio.SelectedIndex = 0;

            _filtroBarberos.Clear();
            _filtroBarberos.Add(new Barbero("Todos los barberos", "Todos", 1));
            _filtroBarberos.AddRange(barberos);
            CboFiltroBarbero.ItemsSource = null;
            CboFiltroBarbero.ItemsSource = _filtroBarberos;
            CboFiltroBarbero.SelectedIndex = 0;

            CargarCitas();
        }
        catch (Exception ex)
        {
            _ = DialogoHelper.MostrarAsync(this, "Error al cargar agenda", ex.Message);
        }
    }

    private void CargarCitas()
    {
        using var db = new SalonDbContext();
        var citaService = new CitaService(db);

        DateTime? fecha = ChkFiltrarFecha.IsChecked == true ? DpFiltroFecha.Date.DateTime.Date : null;

        int? barberoId = null;
        if (CboFiltroBarbero.SelectedItem is Barbero b && b.Id > 0)
            barberoId = b.Id;

        EstadoCita? estado = CboFiltroEstado.SelectedIndex switch
        {
            1 => EstadoCita.Pendiente,
            2 => EstadoCita.EnAtencion,
            3 => EstadoCita.Completada,
            4 => EstadoCita.Cancelada,
            _ => null
        };

        LstCitas.ItemsSource = citaService.ListarCitas(fecha, barberoId, estado);
    }

    private async void BtnAgendar_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (CboCliente.SelectedItem is not Cliente cliente ||
                CboBarbero.SelectedItem is not Barbero barbero ||
                CboServicio.SelectedItem is not Servicio servicio)
            {
                await DialogoHelper.MostrarAsync(this, "Datos incompletos", "Seleccione cliente, barbero y servicio.");
                return;
            }

            DateTime inicio = DpFechaCita.Date.DateTime.Date + TpHoraCita.Time;

            using var db = new SalonDbContext();
            var citaService = new CitaService(db);
            var cita = citaService.AgendarCita(cliente.Id, barbero.Id, servicio.Id, inicio);

            CargarCitas();
            await DialogoHelper.MostrarAsync(this, "Cita agendada",
                $"Cita registrada para {cliente.Nombre} con {barbero.Nombre} el {cita.HorarioTexto}.");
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

    private void BtnFiltrar_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            CargarCitas();
        }
        catch (Exception ex)
        {
            _ = DialogoHelper.MostrarAsync(this, "Error", ex.Message);
        }
    }

    private void BtnLimpiarFiltros_Click(object sender, RoutedEventArgs e)
    {
        ChkFiltrarFecha.IsChecked = false;
        if (CboFiltroBarbero.Items.Count > 0) CboFiltroBarbero.SelectedIndex = 0;
        CboFiltroEstado.SelectedIndex = 0;
        CargarCitas();
    }

    private async void BtnIniciar_Click(object sender, RoutedEventArgs e)
    {
        if (LstCitas.SelectedItem is not Cita cita)
        {
            await DialogoHelper.MostrarAsync(this, "Selección requerida", "Seleccione una cita de la lista.");
            return;
        }

        try
        {
            using var db = new SalonDbContext();
            new CitaService(db).IniciarCita(cita.Id);
            CargarCitas();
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

    private async void BtnCompletar_Click(object sender, RoutedEventArgs e)
    {
        if (LstCitas.SelectedItem is not Cita cita)
        {
            await DialogoHelper.MostrarAsync(this, "Selección requerida", "Seleccione una cita de la lista.");
            return;
        }

        try
        {
            using var db = new SalonDbContext();
            var comision = new CitaService(db).CompletarCita(cita.Id);
            CargarCitas();

            await DialogoHelper.MostrarAsync(this, "Cita Completada",
                $"Cita cerrada exitosamente.\n\n" +
                $"Servicio cobrado: RD${comision.MontoServicio:N2}\n" +
                $"Costo de insumo descontado: RD${comision.CostoInsumo:N2}\n" +
                $"Comisión generada para {comision.BarberoNombre}: RD${comision.MontoComision:N2}");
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

    private async void BtnCancelar_Click(object sender, RoutedEventArgs e)
    {
        if (LstCitas.SelectedItem is not Cita cita)
        {
            await DialogoHelper.MostrarAsync(this, "Selección requerida", "Seleccione una cita de la lista.");
            return;
        }

        try
        {
            using var db = new SalonDbContext();
            new CitaService(db).CancelarCita(cita.Id);
            CargarCitas();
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
