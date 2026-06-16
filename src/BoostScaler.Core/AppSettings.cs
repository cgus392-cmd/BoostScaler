using System.Text.Json;
using System.Text.Json.Serialization;

namespace BoostScaler.Core;

public enum ProcessingMode { Local, Online }

public enum OutputFormat { Png, Jpeg, Webp }

/// <summary>
/// Preferencias del usuario, persistidas en JSON en LocalAppData.
/// </summary>
public sealed class AppSettings
{
    // --- General ---
    public string SelectedModelId { get; set; } = ModelCatalog.Default.Id;
    public ProcessingMode Mode { get; set; } = ProcessingMode.Local;
    public string Theme { get; set; } = "System"; // System | Light | Dark

    // --- Motor local ---
    public bool UseDirectML { get; set; } = true;
    public int TileSize { get; set; } = 384;
    public int Overlap { get; set; } = 16;

    // --- Salida ---
    public OutputFormat OutputFormat { get; set; } = OutputFormat.Png;
    public int JpegQuality { get; set; } = 90;

    // --- En linea (Replicate) ---
    public string OnlineApiToken { get; set; } = "";
    public string OnlineModelVersion { get; set; } =
        "f121d640bd286e1fdc67f9799164c1d5be36ff74576ee11c803ae5b665dd46aa";

    // ------------------------------------------------------------------

    [JsonIgnore]
    public static string SettingsPath { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "BoostScaler", "settings.json");

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(SettingsPath))
            {
                string json = File.ReadAllText(SettingsPath);
                return JsonSerializer.Deserialize<AppSettings>(json, JsonOptions) ?? new AppSettings();
            }
        }
        catch
        {
            // Si el archivo esta corrupto, volvemos a valores por defecto.
        }
        return new AppSettings();
    }

    public void Save()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
        File.WriteAllText(SettingsPath, JsonSerializer.Serialize(this, JsonOptions));
    }
}
