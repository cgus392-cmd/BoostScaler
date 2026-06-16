using System.Collections.ObjectModel;
using BoostScaler.Core;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.UI.Xaml.Media;

namespace BoostScaler_App.ViewModels;

/// <summary>
/// Estado de la pantalla Home (la orquestacion vive en el code-behind, que
/// necesita acceso a la ventana para los selectores de archivo).
/// </summary>
public partial class HomeViewModel : ObservableObject
{
    public ObservableCollection<ModelInfo> AvailableModels { get; } = new();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanProcess))]
    public partial ModelInfo? SelectedModel { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanProcess))]
    public partial bool HasInput { get; set; }

    [ObservableProperty]
    public partial bool HasResult { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanProcess))]
    [NotifyPropertyChangedFor(nameof(IsIdle))]
    public partial bool IsBusy { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanProcess))]
    public partial bool IsOnline { get; set; }

    [ObservableProperty]
    public partial bool NoModels { get; set; }

    [ObservableProperty]
    public partial double ProgressValue { get; set; }

    [ObservableProperty]
    public partial bool IsProgressIndeterminate { get; set; }

    [ObservableProperty]
    public partial string StatusText { get; set; } = "Carga una imagen para empezar.";

    [ObservableProperty]
    public partial string InputInfo { get; set; } = "";

    [ObservableProperty]
    public partial string OutputInfo { get; set; } = "";

    [ObservableProperty]
    public partial ImageSource? BeforeSource { get; set; }

    [ObservableProperty]
    public partial ImageSource? AfterSource { get; set; }

    public bool CanProcess => HasInput && !IsBusy && (IsOnline || SelectedModel is not null);

    public bool IsIdle => !IsBusy;
}
