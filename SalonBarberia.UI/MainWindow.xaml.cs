using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using SalonBarberia.UI.Paginas;
using Windows.Graphics;
using Windows.UI;

namespace SalonBarberia.UI;

public sealed partial class MainWindow : Window
{
    private Button? _currentButton;

    public MainWindow()
    {
        InitializeComponent();
        ConfigurarBarraTituloExtendida();

        // Navegar a la primera página por defecto
        NavigateTo("Citas");
        HighlightButton(BtnCitas);

        if (!string.IsNullOrEmpty(App.ErrorInicializacionBD))
        {
            Activated += MainWindow_ActivatedAvisoBD;
        }
    }

    private void ConfigurarBarraTituloExtendida()
    {
        ExtendsContentIntoTitleBar = true;
        SetTitleBar(AppTitleBar);

        if (AppWindowTitleBar.IsCustomizationSupported())
        {
            var titleBar = AppWindow.TitleBar;
            titleBar.ExtendsContentIntoTitleBar = true;
            titleBar.PreferredHeightOption = TitleBarHeightOption.Tall;
            titleBar.ButtonBackgroundColor = Colors.Transparent;
            titleBar.ButtonInactiveBackgroundColor = Colors.Transparent;
            titleBar.ButtonForegroundColor = Colors.White;
            titleBar.ButtonHoverForegroundColor = Colors.White;
            titleBar.ButtonHoverBackgroundColor = Color.FromArgb(0x22, 0xFF, 0xFF, 0xFF);
            titleBar.ButtonPressedForegroundColor = Colors.White;
            titleBar.ButtonPressedBackgroundColor = Color.FromArgb(0x35, 0xFF, 0xFF, 0xFF);
            titleBar.ButtonInactiveForegroundColor = Color.FromArgb(0x99, 0xFF, 0xFF, 0xFF);
        }

        AppWindow.Resize(new SizeInt32(1280, 820));
    }

    private async void MainWindow_ActivatedAvisoBD(object sender, WindowActivatedEventArgs args)
    {
        Activated -= MainWindow_ActivatedAvisoBD;
        if (Content?.XamlRoot is null || string.IsNullOrEmpty(App.ErrorInicializacionBD))
            return;

        var dialog = new ContentDialog
        {
            Title = "Aviso de Base de Datos",
            Content = App.ErrorInicializacionBD,
            CloseButtonText = "Aceptar",
            XamlRoot = Content.XamlRoot
        };
        await dialog.ShowAsync();
    }

    private void NavButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button button)
            return;

        string? tag = button.Tag?.ToString();
        if (tag is not null)
        {
            NavigateTo(tag);
            HighlightButton(button);
        }
    }

    private void NavigateTo(string pageTag)
    {
        Type? pagina = pageTag switch
        {
            "Citas" => typeof(CitasPage),
            "Clientes" => typeof(ClientesPage),
            "Barberos" => typeof(BarberosPage),
            "Servicios" => typeof(ServiciosPage),
            "Insumos" => typeof(InsumosPage),
            "Reportes" => typeof(ReportesPage),
            _ => null
        };

        if (pagina is not null)
        {
            ContentFrame.Navigate(pagina);
        }
    }

    private void HighlightButton(Button button)
    {
        // Remover highlight del botón anterior
        if (_currentButton is not null)
        {
            _currentButton.Style = Application.Current.Resources["NavigationButtonStyle"] as Style;
        }

        // Destacar el botón actual
        _currentButton = button;
        button.Style = Application.Current.Resources["NavigationButtonActiveStyle"] as Style;
    }
}
