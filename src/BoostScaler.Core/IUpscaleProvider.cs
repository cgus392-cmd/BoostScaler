using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

namespace BoostScaler.Core;

/// <summary>
/// Abstraccion de un motor de reescalado. Permite intercambiar el procesamiento
/// local (DirectML) por uno en linea (API en la nube) sin tocar la interfaz.
/// </summary>
public interface IUpscaleProvider : IDisposable
{
    /// <summary>Nombre legible del proveedor (se muestra en la UI).</summary>
    string Name { get; }

    /// <summary>Factor de escala que aplica este proveedor.</summary>
    int Scale { get; }

    /// <summary>Reescala una imagen de forma asincrona, informando el avance en [0,1].</summary>
    Task<Image<Rgb24>> UpscaleAsync(
        Image<Rgb24> source,
        IProgress<double>? progress = null,
        CancellationToken cancellationToken = default);
}
