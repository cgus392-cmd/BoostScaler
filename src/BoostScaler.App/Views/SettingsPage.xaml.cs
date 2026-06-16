using BoostScaler_App.Services;
using BoostScaler_App.ViewModels;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace BoostScaler_App.Views;

public sealed partial class SettingsPage : Page
{
    public SettingsViewModel ViewModel { get; } = new();

    public SettingsPage()
    {
        InitializeComponent();
        ViewModel.ThemeChanged += OnThemeChanged;
        Loaded += OnLoaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        TokenBox.Password = AppServices.Settings.OnlineApiToken;
    }

    private void OnThemeChanged(string theme)
    {
        if (App.Window is MainWindow mw)
            mw.ApplyTheme(theme);
    }

    private void TokenBox_PasswordChanged(object sender, RoutedEventArgs e)
    {
        AppServices.Settings.OnlineApiToken = TokenBox.Password;
        AppServices.SaveSettings();
    }
}
