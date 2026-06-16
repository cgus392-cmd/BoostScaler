using BoostScaler_App.Services;
using BoostScaler_App.ViewModels;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace BoostScaler_App.Views;

public sealed partial class ModelsPage : Page
{
    public ModelsViewModel ViewModel { get; } = new();

    public ModelsPage()
    {
        InitializeComponent();
        foreach (var item in ViewModel.Items)
            item.DownloadFailed += OnDownloadFailed;
    }

    private async void OnDownloadFailed(string message)
    {
        var dialog = new ContentDialog
        {
            Title = "Error de descarga",
            Content = message,
            CloseButtonText = "Entendido",
            XamlRoot = XamlRoot,
        };
        await dialog.ShowAsync();
    }

    private async void OpenFolder_Click(object sender, RoutedEventArgs e)
    {
        var folder = await Windows.Storage.StorageFolder.GetFolderFromPathAsync(AppServices.Models.ModelsDirectory);
        await Windows.System.Launcher.LaunchFolderAsync(folder);
    }
}
