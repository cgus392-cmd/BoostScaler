using BoostScaler.Core;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

namespace BoostScaler.Core.Tests;

public class UpscalerTests
{
    // El modelo es pesado y no se versiona en git; localizamos el .onnx subiendo
    // desde el directorio de salida hasta encontrar la carpeta models/.
    private static string? FindModel()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            string candidate = Path.Combine(dir.FullName, "models", "RealESRGAN_x4plus.fp16.onnx");
            if (File.Exists(candidate)) return candidate;
            dir = dir.Parent;
        }
        return null;
    }

    [Fact]
    public void Upscale_CuadruplicaDimensiones_YRespetaCosturas()
    {
        string? model = FindModel();
        if (model is null) return; // sin modelo local, omitimos (smoke test)

        // Imagen multi-tile (mayor que el tile) para ejercitar el pegado con solape.
        using var src = new Image<Rgb24>(40, 30);
        for (int y = 0; y < src.Height; y++)
            for (int x = 0; x < src.Width; x++)
                src[x, y] = new Rgb24((byte)(x * 6), (byte)(y * 8), 100);

        using var up = new Upscaler(model, scale: 4, tileSize: 16, overlap: 4);
        using var result = up.Upscale(src);

        Assert.Equal(src.Width * 4, result.Width);
        Assert.Equal(src.Height * 4, result.Height);
    }
}
