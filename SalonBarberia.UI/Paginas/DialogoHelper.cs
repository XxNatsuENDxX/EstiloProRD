using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace SalonBarberia.UI.Paginas;

/// <summary>
/// Pequeño ayudante común para mostrar avisos y mensajes de error amigables en WinUI 3.
/// </summary>
public static class DialogoHelper
{
    public static async Task MostrarAsync(FrameworkElement origen, string titulo, string mensaje)
    {
        if (origen.XamlRoot is null)
            return;

        var dialog = new ContentDialog
        {
            Title = titulo,
            Content = mensaje,
            CloseButtonText = "Aceptar",
            XamlRoot = origen.XamlRoot
        };

        await dialog.ShowAsync();
    }
}
