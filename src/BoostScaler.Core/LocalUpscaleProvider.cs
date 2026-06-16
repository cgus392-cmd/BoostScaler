using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

namespace BoostScaler.Core;

/// <summary>
/// Proveedor local: ejecuta el modelo ONNX en la GPU (DirectML) o CPU mediante
/// <see cref="Upscaler"/>. El procesamiento corre en un hilo del pool para no
/// bloquear la interfaz.
/// </summary>
public sealed class LocalUpscaleProvider : IUpscaleProvider
{
    private readonly Upscaler _upscaler;

    public LocalUpscaleProvider(string modelPath, int scale = 4, int tileSize = 384, int overlap = 16, bool useDirectML = true)
    {
        _upscaler = new Upscaler(modelPath, scale, tileSize, overlap, useDirectML);
    }

    public string Name => $"Local · {_upscaler.Provider}";

    public int Scale => _upscaler.Scale;

    /// <summary>Proveedor de ejecucion real ("DirectML" o "CPU").</summary>
    public string Backend => _upscaler.Provider;

    public Task<Image<Rgb24>> UpscaleAsync(
        Image<Rgb24> source,
        IProgress<double>? progress = null,
        CancellationToken cancellationToken = default)
        => Task.Run(() => _upscaler.Upscale(source, progress, cancellationToken), cancellationToken);

    public void Dispose() => _upscaler.Dispose();
}
