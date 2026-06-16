using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace BoostScaler_App.Views;

public sealed partial class InicioPage : Page
{
    public InicioPage()
    {
        InitializeComponent();
    }

    private void QuickAction_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement fe && fe.Tag is string tag && App.Window is MainWindow mw)
            mw.NavigateTo(tag);
    }
}
