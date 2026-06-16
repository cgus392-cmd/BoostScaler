using System;
using System.Linq;
using System.Threading.Tasks;
using BoostScaler_App.Services;
using BoostScaler_App.Views;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Animation;

namespace BoostScaler_App;

/// <summary>
/// Ventana principal: barra de titulo Lucent + NavigationView con las paginas,
/// y una pantalla de carga inicial al estilo Fluent.
/// </summary>
public sealed partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();

        ExtendsContentIntoTitleBar = true;
        SetTitleBar(AppTitleBar);
        AppWindow.SetIcon("Assets/AppIcon.ico");

        ApplyTheme(AppServices.Settings.Theme);

        ContentFrame.Navigate(typeof(InicioPage), null, new EntranceNavigationTransitionInfo());
        RootGrid.Loaded += OnLoaded;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        // Pantalla de carga breve, luego desvanecer.
        await Task.Delay(1700);

        var fade = new DoubleAnimation
        {
            To = 0,
            Duration = new Duration(TimeSpan.FromMilliseconds(350)),
            EnableDependentAnimation = true,
        };
        Storyboard.SetTarget(fade, LoadingOverlay);
        Storyboard.SetTargetProperty(fade, "Opacity");

        var sb = new Storyboard();
        sb.Children.Add(fade);
        sb.Completed += (_, _) => LoadingOverlay.Visibility = Visibility.Collapsed;
        sb.Begin();
    }

    /// <summary>Aplica el tema seleccionado (o el del sistema) al contenido raiz.</summary>
    public void ApplyTheme(string theme)
    {
        if (RootGrid is null) return;
        RootGrid.RequestedTheme = theme switch
        {
            "Light" => ElementTheme.Light,
            "Dark" => ElementTheme.Dark,
            _ => ElementTheme.Default,
        };
    }

    /// <summary>Permite navegar desde otras paginas (p. ej. accesos directos del Inicio).</summary>
    public void NavigateTo(string tag)
    {
        var item = Nav.MenuItems.Concat(Nav.FooterMenuItems)
            .OfType<NavigationViewItem>()
            .FirstOrDefault(i => (i.Tag as string) == tag);
        if (item is not null)
            Nav.SelectedItem = item;
    }

    private void Nav_SelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
    {
        if (args.SelectedItem is not NavigationViewItem item) return;

        Type page = (item.Tag as string) switch
        {
            "home" => typeof(InicioPage),
            "upscale" => typeof(HomePage),
            "models" => typeof(ModelsPage),
            "settings" => typeof(SettingsPage),
            "about" => typeof(AboutPage),
            _ => typeof(InicioPage),
        };

        if (ContentFrame.CurrentSourcePageType != page)
            ContentFrame.Navigate(page, null, new EntranceNavigationTransitionInfo());
    }
}
