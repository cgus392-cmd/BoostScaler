using BoostScaler.Core;

namespace BoostScaler_App.Services;

/// <summary>
/// Localizador de servicios sencillo y compartido por toda la app:
/// preferencias del usuario y gestor de modelos.
/// </summary>
public static class AppServices
{
    public static AppSettings Settings { get; private set; } = AppSettings.Load();

    public static ModelManager Models { get; } = new ModelManager();

    public static void SaveSettings() => Settings.Save();
}
