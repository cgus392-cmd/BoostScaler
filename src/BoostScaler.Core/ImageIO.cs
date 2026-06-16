using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Jpeg;
using SixLabors.ImageSharp.Formats.Png;
using SixLabors.ImageSharp.Formats.Webp;
using SixLabors.ImageSharp.PixelFormats;

namespace BoostScaler.Core;

/// <summary>
/// Utilidades de carga/guardado de imagen, manteniendo el Core independiente de la UI.
/// </summary>
public static class ImageIO
{
    /// <summary>Extension de archivo recomendada para un formato.</summary>
    public static string Extension(OutputFormat format) => format switch
    {
        OutputFormat.Jpeg => ".jpg",
        OutputFormat.Webp => ".webp",
        _ => ".png",
    };

    /// <summary>Guarda la imagen en disco con el formato y calidad indicados.</summary>
    public static async Task SaveAsync(Image<Rgb24> image, string path, OutputFormat format, int jpegQuality = 90, CancellationToken ct = default)
    {
        switch (format)
        {
            case OutputFormat.Jpeg:
                await image.SaveAsync(path, new JpegEncoder { Quality = Math.Clamp(jpegQuality, 1, 100) }, ct).ConfigureAwait(false);
                break;
            case OutputFormat.Webp:
                await image.SaveAsync(path, new WebpEncoder { Quality = Math.Clamp(jpegQuality, 1, 100) }, ct).ConfigureAwait(false);
                break;
            default:
                await image.SaveAsync(path, new PngEncoder(), ct).ConfigureAwait(false);
                break;
        }
    }

    /// <summary>Codifica la imagen como PNG en memoria (para previsualizar en la UI).</summary>
    public static MemoryStream ToPngStream(Image<Rgb24> image)
    {
        var ms = new MemoryStream();
        image.Save(ms, new PngEncoder());
        ms.Position = 0;
        return ms;
    }
}
