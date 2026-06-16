using System.Reflection;
using BoostScaler.Core;
using Microsoft.ML.OnnxRuntime;
using Microsoft.UI.Xaml.Controls;

namespace BoostScaler_App.Views;

public sealed partial class AboutPage : Page
{
    public AboutPage()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }

    private void OnLoaded(object sender, Microsoft.UI.Xaml.RoutedEventArgs e)
    {
        var version = Assembly.GetExecutingAssembly().GetName().Version;
        VersionText.Text = $"Versión {version?.ToString(3) ?? "1.0.0"}";

        try
        {
            var providers = OrtEnv.Instance().GetAvailableProviders();
            bool dml = providers.Contains("DmlExecutionProvider");
            HardwareText.Text = dml
                ? "Aceleración por GPU disponible (DirectML). El procesamiento local usará tu tarjeta gráfica."
                : "No se detectó GPU compatible con DirectML; el modo local usará la CPU.";
        }
        catch
        {
            HardwareText.Text = "No se pudo consultar el estado de la GPU.";
        }
    }
}
