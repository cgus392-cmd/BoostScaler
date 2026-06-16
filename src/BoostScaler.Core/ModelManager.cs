namespace BoostScaler.Core;

/// <summary>
/// Gestiona los modelos en disco: ubicacion, estado de instalacion, descarga
/// con progreso y borrado. Estilo "SDK manager".
/// </summary>
public sealed class ModelManager
{
    private readonly HttpClient _http;

    /// <summary>Carpeta donde se guardan los modelos descargados.</summary>
    public string ModelsDirectory { get; }

    public ModelManager(string? modelsDirectory = null, HttpClient? http = null)
    {
        ModelsDirectory = modelsDirectory ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "BoostScaler", "models");
        Directory.CreateDirectory(ModelsDirectory);
        _http = http ?? new HttpClient();
    }

    /// <summary>Ruta en disco del archivo del modelo (exista o no).</summary>
    public string GetModelPath(ModelInfo model) => Path.Combine(ModelsDirectory, model.FileName);

    /// <summary>Indica si el modelo ya esta descargado y parece valido.</summary>
    public bool IsInstalled(ModelInfo model)
    {
        string path = GetModelPath(model);
        return File.Exists(path) && new FileInfo(path).Length > 1_000_000; // > 1 MB
    }

    /// <summary>Modelos del catalogo ya instalados.</summary>
    public IEnumerable<ModelInfo> InstalledModels => ModelCatalog.All.Where(IsInstalled);

    /// <summary>
    /// Descarga un modelo informando el avance en [0,1]. Escribe primero a un
    /// archivo temporal y lo renombra al terminar, para no dejar descargas a medias.
    /// </summary>
    public async Task DownloadAsync(ModelInfo model, IProgress<double>? progress = null, CancellationToken cancellationToken = default)
    {
        string finalPath = GetModelPath(model);
        string tempPath = finalPath + ".download";

        using var response = await _http.GetAsync(
            model.DownloadUrl, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();

        long? total = response.Content.Headers.ContentLength;
        await using (var src = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false))
        await using (var dst = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            var buffer = new byte[81920];
            long read = 0;
            int n;
            while ((n = await src.ReadAsync(buffer, cancellationToken).ConfigureAwait(false)) > 0)
            {
                await dst.WriteAsync(buffer.AsMemory(0, n), cancellationToken).ConfigureAwait(false);
                read += n;
                if (total is > 0)
                    progress?.Report(Math.Min(1.0, (double)read / total.Value));
            }
        }

        if (File.Exists(finalPath)) File.Delete(finalPath);
        File.Move(tempPath, finalPath);
        progress?.Report(1.0);
    }

    /// <summary>Elimina un modelo descargado.</summary>
    public void Delete(ModelInfo model)
    {
        string path = GetModelPath(model);
        if (File.Exists(path)) File.Delete(path);
    }
}
