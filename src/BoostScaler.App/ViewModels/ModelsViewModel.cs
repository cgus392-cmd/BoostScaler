using System.Collections.ObjectModel;
using BoostScaler.Core;
using BoostScaler_App.Services;
using CommunityToolkit.Mvvm.ComponentModel;

namespace BoostScaler_App.ViewModels;

/// <summary>
/// Lista de modelos del catalogo con su estado, para la pagina Modelos.
/// </summary>
public partial class ModelsViewModel : ObservableObject
{
    public ObservableCollection<ModelItemViewModel> Items { get; } = new();

    public string ModelsLocation => AppServices.Models.ModelsDirectory;

    public ModelsViewModel()
    {
        foreach (var model in ModelCatalog.All)
            Items.Add(new ModelItemViewModel(model, AppServices.Models));
    }
}
