using BoostScaler.Core;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace BoostScaler_App.ViewModels;

/// <summary>
/// Un modelo del catalogo con su estado de descarga, para la pagina Modelos.
/// </summary>
public partial class ModelItemViewModel : ObservableObject
{
    private readonly ModelManager _manager;
    private CancellationTokenSource? _cts;

    public ModelInfo Model { get; }

    public string DisplayName => Model.DisplayName;
    public string Description => Model.Description;
    public string SizeText => $"{Model.SizeMB:0.#} MB  ·  x{Model.Scale}  ·  {Model.Category}";

    /// <summary>Se dispara cuando una descarga falla, con el mensaje de error.</summary>
    public event Action<string>? DownloadFailed;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatusText))]
    [NotifyPropertyChangedFor(nameof(CanDownload))]
    [NotifyPropertyChangedFor(nameof(CanDelete))]
    [NotifyCanExecuteChangedFor(nameof(DownloadCommand))]
    [NotifyCanExecuteChangedFor(nameof(DeleteCommand))]
    public partial bool IsInstalled { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanDownload))]
    [NotifyPropertyChangedFor(nameof(CanDelete))]
    [NotifyCanExecuteChangedFor(nameof(DownloadCommand))]
    [NotifyCanExecuteChangedFor(nameof(DeleteCommand))]
    public partial bool IsBusy { get; set; }

    [ObservableProperty]
    public partial double ProgressValue { get; set; }

    public string StatusText => IsInstalled ? "Instalado" : "No descargado";
    public bool CanDownload => !IsInstalled && !IsBusy;
    public bool CanDelete => IsInstalled && !IsBusy;
    public bool IsRecommended => Model.IsRecommended;

    public ModelItemViewModel(ModelInfo model, ModelManager manager)
    {
        Model = model;
        _manager = manager;
        IsInstalled = manager.IsInstalled(model);
    }

    [RelayCommand(CanExecute = nameof(CanDownload))]
    private async Task DownloadAsync()
    {
        try
        {
            IsBusy = true;
            ProgressValue = 0;
            _cts = new CancellationTokenSource();
            var progress = new Progress<double>(p => ProgressValue = p * 100);
            await _manager.DownloadAsync(Model, progress, _cts.Token);
            IsInstalled = true;
        }
        catch (OperationCanceledException)
        {
            // descarga cancelada: no es error
        }
        catch (Exception ex)
        {
            DownloadFailed?.Invoke($"No se pudo descargar {DisplayName}.\n{ex.Message}");
        }
        finally
        {
            IsBusy = false;
            _cts?.Dispose();
            _cts = null;
        }
    }

    [RelayCommand(CanExecute = nameof(CanDelete))]
    private void Delete()
    {
        _manager.Delete(Model);
        IsInstalled = false;
        ProgressValue = 0;
    }

    public void CancelDownload() => _cts?.Cancel();
}
