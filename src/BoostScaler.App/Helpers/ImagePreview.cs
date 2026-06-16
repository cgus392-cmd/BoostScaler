using BoostScaler.Core;
using Microsoft.UI.Xaml.Media.Imaging;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using Windows.Storage.Streams;

namespace BoostScaler_App.Helpers;

/// <summary>
/// Convierte imagenes a fuentes que la UI de WinUI puede mostrar.
/// </summary>
public static class ImagePreview
{
    /// <summary>Carga una imagen desde una ruta de archivo.</summary>
    public static BitmapImage FromPath(string path) => new(new Uri(path));

    /// <summary>
    /// Convierte una imagen de ImageSharp en un BitmapImage en memoria.
    /// La codificacion PNG (costosa en imagenes grandes) se hace en un hilo de
    /// fondo para no congelar la UI, y la previsualizacion se decodifica a un
    /// ancho acotado (la resolucion completa se conserva aparte para guardar).
    /// </summary>
    public static async Task<BitmapImage> FromImageAsync(Image<Rgb24> image)
    {
        int decodeWidth = Math.Min(image.Width, 2048);

        byte[] bytes = await Task.Run(() =>
        {
            using var png = ImageIO.ToPngStream(image);
            return png.ToArray();
        });

        var ras = new InMemoryRandomAccessStream();
        using (var writer = new DataWriter(ras.GetOutputStreamAt(0)))
        {
            writer.WriteBytes(bytes);
            await writer.StoreAsync();
            await writer.FlushAsync();
            writer.DetachStream();
        }
        ras.Seek(0);

        var bmp = new BitmapImage { DecodePixelWidth = decodeWidth };
        await bmp.SetSourceAsync(ras);
        return bmp;
    }
}
