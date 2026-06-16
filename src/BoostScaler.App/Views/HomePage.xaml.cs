using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using BoostScaler.Core;
using BoostScaler_App.Helpers;
using BoostScaler_App.Services;
using BoostScaler_App.ViewModels;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using Windows.ApplicationModel.DataTransfer;
using Windows.Foundation;
using Windows.Storage;
using Windows.Storage.Pickers;
using SixImage = SixLabors.ImageSharp.Image;

namespace BoostScaler_App.Views;

public sealed partial class HomePage : Page
{
    public HomeViewModel ViewModel { get; } = new();

    private Image<Rgb24>? _inputImage;
    private Image<Rgb24>? _resultImage;
    private CancellationTokenSource? _cts;

    public HomePage()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        RefreshModels();
        ViewModel.IsOnline = AppServices.Settings.Mode == ProcessingMode.Online;
        ViewModel.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName is nameof(HomeViewModel.SelectedModel) or nameof(HomeViewModel.IsOnline))
                PersistSelection();
        };
    }

    private void RefreshModels()
    {
        ViewModel.AvailableModels.Clear();
        foreach (var m in AppServices.Models.InstalledModels)
            ViewModel.AvailableModels.Add(m);

        ViewModel.NoModels = ViewModel.AvailableModels.Count == 0;
        ViewModel.SelectedModel =
            ViewModel.AvailableModels.FirstOrDefault(m => m.Id == AppServices.Settings.SelectedModelId)
            ?? ViewModel.AvailableModels.FirstOrDefault();
    }

    private void PersistSelection()
    {
        if (ViewModel.SelectedModel is not null)
            AppServices.Settings.SelectedModelId = ViewModel.SelectedModel.Id;
        AppServices.Settings.Mode = ViewModel.IsOnline ? ProcessingMode.Online : ProcessingMode.Local;
        AppServices.SaveSettings();
    }

    // ---------- Carga de imagen ----------

    private async void PickImage_Click(object sender, RoutedEventArgs e)
    {
        var picker = new FileOpenPicker();
        WinRT.Interop.InitializeWithWindow.Initialize(picker, App.WindowHandle);
        picker.ViewMode = PickerViewMode.Thumbnail;
        picker.SuggestedStartLocation = PickerLocationId.PicturesLibrary;
        foreach (var ext in new[] { ".png", ".jpg", ".jpeg", ".webp", ".bmp" })
            picker.FileTypeFilter.Add(ext);

        var file = await picker.PickSingleFileAsync();
        if (file is not null)
            await SetInputAsync(file.Path);
    }

    private void DropZone_DragOver(object sender, DragEventArgs e)
    {
        e.AcceptedOperation = DataPackageOperation.Copy;
        if (e.DragUIOverride is not null)
        {
            e.DragUIOverride.Caption = "Soltar para cargar";
            e.DragUIOverride.IsCaptionVisible = true;
        }
    }

    private async void DropZone_Drop(object sender, DragEventArgs e)
    {
        if (!e.DataView.Contains(StandardDataFormats.StorageItems)) return;
        var items = await e.DataView.GetStorageItemsAsync();
        if (items.OfType<StorageFile>().FirstOrDefault() is { } file)
            await SetInputAsync(file.Path);
    }

    private async Task SetInputAsync(string path)
    {
        try
        {
            var img = await Task.Run(() => SixImage.Load<Rgb24>(path));
            _inputImage?.Dispose();
            _inputImage = img;

            _resultImage?.Dispose();
            _resultImage = null;

            ViewModel.BeforeSource = ImagePreview.FromPath(path);
            ViewModel.AfterSource = null;
            ViewModel.HasInput = true;
            ViewModel.HasResult = false;
            ViewModel.InputInfo = $"{img.Width}×{img.Height}";
            ViewModel.OutputInfo = "";
            ViewModel.StatusText = $"Imagen cargada: {Path.GetFileName(path)} ({img.Width}×{img.Height}). Pulsa Mejorar.";
            UpdateCompareClip();
        }
        catch (Exception ex)
        {
            await ShowErrorAsync($"No se pudo abrir la imagen.\n{ex.Message}");
        }
    }

    // ---------- Proceso ----------

    private async void Process_Click(object sender, RoutedEventArgs e)
    {
        if (!ViewModel.CanProcess || _inputImage is null) return;

        var settings = AppServices.Settings;
        IUpscaleProvider? provider = null;
        _cts = new CancellationTokenSource();
        ViewModel.IsBusy = true;
        ViewModel.HasResult = false;
        ViewModel.ProgressValue = 0;

        var progress = new Progress<double>(p => ViewModel.ProgressValue = p * 100);

        try
        {
            if (ViewModel.IsOnline)
            {
                if (string.IsNullOrWhiteSpace(settings.OnlineApiToken))
                {
                    await ShowErrorAsync("Para el modo en línea necesitas configurar tu token de API en Ajustes.");
                    return;
                }
                ViewModel.IsProgressIndeterminate = false;
                ViewModel.StatusText = "Enviando a la nube…";
                var cfg = new OnlineProviderConfig
                {
                    ApiToken = settings.OnlineApiToken,
                    ModelVersion = settings.OnlineModelVersion,
                    Scale = ViewModel.SelectedModel?.Scale ?? 4,
                };
                provider = new OnlineUpscaleProvider(cfg);
            }
            else
            {
                var model = ViewModel.SelectedModel!;
                string modelPath = AppServices.Models.GetModelPath(model);
                ViewModel.IsProgressIndeterminate = false;
                ViewModel.StatusText = "Procesando en tu GPU…";
                provider = new LocalUpscaleProvider(modelPath, model.Scale, settings.TileSize, settings.Overlap, settings.UseDirectML);
            }

            var result = await provider.UpscaleAsync(_inputImage, progress, _cts.Token);
            _resultImage?.Dispose();
            _resultImage = result;

            ViewModel.AfterSource = await ImagePreview.FromImageAsync(result);
            ViewModel.HasResult = true;
            ViewModel.OutputInfo = $"Resultado: {result.Width}×{result.Height} (x{provider.Scale}) · {provider.Name}";
            ViewModel.StatusText = "¡Listo! Desliza el control para comparar antes/después.";
            CompareSlider.Value = 0.5;
            UpdateCompareClip();
        }
        catch (OperationCanceledException)
        {
            ViewModel.StatusText = "Operación cancelada.";
        }
        catch (Exception ex)
        {
            ViewModel.StatusText = "Error al procesar.";
            await ShowErrorAsync(ex.Message);
        }
        finally
        {
            provider?.Dispose();
            ViewModel.IsBusy = false;
            _cts?.Dispose();
            _cts = null;
        }
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => _cts?.Cancel();

    // ---------- Guardar ----------

    private async void Save_Click(object sender, RoutedEventArgs e)
    {
        if (_resultImage is null) return;

        var picker = new FileSavePicker();
        WinRT.Interop.InitializeWithWindow.Initialize(picker, App.WindowHandle);
        picker.SuggestedStartLocation = PickerLocationId.PicturesLibrary;
        picker.SuggestedFileName = "boostscaler_resultado";
        picker.FileTypeChoices.Add("PNG", new[] { ".png" });
        picker.FileTypeChoices.Add("JPEG", new[] { ".jpg" });
        picker.FileTypeChoices.Add("WEBP", new[] { ".webp" });

        var file = await picker.PickSaveFileAsync();
        if (file is null) return;

        var fmt = Path.GetExtension(file.Path).ToLowerInvariant() switch
        {
            ".jpg" or ".jpeg" => OutputFormat.Jpeg,
            ".webp" => OutputFormat.Webp,
            _ => OutputFormat.Png,
        };

        try
        {
            await ImageIO.SaveAsync(_resultImage, file.Path, fmt, AppServices.Settings.JpegQuality);
            ViewModel.StatusText = $"Guardado en {file.Path}";
        }
        catch (Exception ex)
        {
            await ShowErrorAsync($"No se pudo guardar.\n{ex.Message}");
        }
    }

    // ---------- Comparador ----------

    private void CompareHost_SizeChanged(object sender, SizeChangedEventArgs e) => UpdateCompareClip();

    private void CompareSlider_ValueChanged(object sender, Microsoft.UI.Xaml.Controls.Primitives.RangeBaseValueChangedEventArgs e) => UpdateCompareClip();

    private void UpdateCompareClip()
    {
        if (CompareHost is null || BeforeClip is null) return;
        double w = CompareHost.ActualWidth;
        double h = CompareHost.ActualHeight;
        double frac = ViewModel.HasResult ? CompareSlider.Value : 1.0;
        BeforeClip.Rect = new Rect(0, 0, w * frac, h);
        DividerLine.Margin = new Thickness(w * frac, 0, 0, 0);
    }

    private async Task ShowErrorAsync(string message)
    {
        var dialog = new ContentDialog
        {
            Title = "BoostScaler",
            Content = message,
            CloseButtonText = "Entendido",
            XamlRoot = XamlRoot,
        };
        await dialog.ShowAsync();
    }
}
