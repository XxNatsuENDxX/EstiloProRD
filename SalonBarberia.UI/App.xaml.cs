using Microsoft.UI.Xaml;
using SalonBarberia.Core.Datos;

namespace SalonBarberia.UI;

public partial class App : Application
{
    private Window? _ventanaPrincipal;
    public static string? ErrorInicializacionBD { get; private set; }

    public App()
    {
        InitializeComponent();
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        try
        {
            using var db = new SalonDbContext();
            InicializadorBD.Inicializar(db);
        }
        catch (Exception ex)
        {
            ErrorInicializacionBD =
                $"No se pudo conectar o inicializar SQL Server LocalDB.\nDetalle: {ex.Message}";
        }

        _ventanaPrincipal = new MainWindow();
        _ventanaPrincipal.Activate();
    }
}
