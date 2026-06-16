using System.ComponentModel;
using BoostScaler.Core;
using BoostScaler_App.Services;
using CommunityToolkit.Mvvm.ComponentModel;

namespace BoostScaler_App.ViewModels;

/// <summary>
/// Preferencias editables. Cada cambio se persiste automaticamente.
/// </summary>
public partial class SettingsViewModel : ObservableObject
{
    private readonly bool _loaded;

    [ObservableProperty]
    public partial bool UseDirectML { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TileSizeText))]
    public partial double TileSizeValue { get; set; }

    [ObservableProperty]
    public partial double OverlapValue { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(QualityText))]
    public partial double JpegQualityValue { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowQuality))]
    public partial int FormatIndex { get; set; }

    [ObservableProperty]
    public partial int ThemeIndex { get; set; }

    [ObservableProperty]
    public partial string OnlineModelVersion { get; set; } = "";

    public bool ShowQuality => FormatIndex != 0;
    public string TileSizeText => $"{(int)TileSizeValue} px";
    public string QualityText => $"{(int)JpegQualityValue}";
    public string ModelsLocation => AppServices.Models.ModelsDirectory;
    public string ThemeString => ThemeIndex switch { 1 => "Light", 2 => "Dark", _ => "System" };

    /// <summary>Se dispara cuando cambia el tema, con el valor (System/Light/Dark).</summary>
    public event Action<string>? ThemeChanged;

    public SettingsViewModel()
    {
        var s = AppServices.Settings;
        UseDirectML = s.UseDirectML;
        TileSizeValue = s.TileSize;
        OverlapValue = s.Overlap;
        JpegQualityValue = s.JpegQuality;
        FormatIndex = s.OutputFormat switch { OutputFormat.Jpeg => 1, OutputFormat.Webp => 2, _ => 0 };
        ThemeIndex = s.Theme switch { "Light" => 1, "Dark" => 2, _ => 0 };
        OnlineModelVersion = s.OnlineModelVersion;
        _loaded = true;
    }

    protected override void OnPropertyChanged(PropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (!_loaded) return;

        Persist();
        if (e.PropertyName == nameof(ThemeIndex))
            ThemeChanged?.Invoke(ThemeString);
    }

    private void Persist()
    {
        var s = AppServices.Settings;
        s.UseDirectML = UseDirectML;
        s.TileSize = (int)TileSizeValue;
        s.Overlap = (int)OverlapValue;
        s.JpegQuality = (int)JpegQualityValue;
        s.OutputFormat = FormatIndex switch { 1 => OutputFormat.Jpeg, 2 => OutputFormat.Webp, _ => OutputFormat.Png };
        s.Theme = ThemeString;
        s.OnlineModelVersion = OnlineModelVersion;
        AppServices.SaveSettings();
    }
}
