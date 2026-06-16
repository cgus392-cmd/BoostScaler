namespace BoostScaler.Core;

/// <summary>
/// Catalogo de modelos disponibles para descargar. Todos son de la familia
/// ESRGAN (entrada/salida NCHW float32 en rango [0,1], shape dinamica) y por
/// tanto compatibles con <see cref="Upscaler"/>.
/// </summary>
public static class ModelCatalog
{
    private const string Repo = "https://huggingface.co/OwlMaster/AllFilesRope/resolve/main";

    public static IReadOnlyList<ModelInfo> All { get; } = new[]
    {
        new ModelInfo
        {
            Id = "realesrgan-x4plus",
            DisplayName = "Real-ESRGAN x4plus",
            Description = "Modelo general x4. Excelente para fotos, posters y flyers. La opcion equilibrada por defecto.",
            Scale = 4,
            FileName = "RealESRGAN_x4plus.fp16.onnx",
            DownloadUrl = $"{Repo}/RealESRGAN_x4plus.fp16.onnx",
            SizeMB = 33.6,
            Category = "General",
            IsRecommended = true,
        },
        new ModelInfo
        {
            Id = "realesr-general-x4v3",
            DisplayName = "RealESR General x4 v3",
            Description = "Ligero y rapido (5 MB). Buen general x4 cuando importa la velocidad.",
            Scale = 4,
            FileName = "realesr-general-x4v3.onnx",
            DownloadUrl = $"{Repo}/realesr-general-x4v3.onnx",
            SizeMB = 4.9,
            Category = "Rapido",
        },
        new ModelInfo
        {
            Id = "ultrasharp-4x",
            DisplayName = "4x UltraSharp",
            Description = "x4 con enfasis en nitidez y detalle. Ideal para texto, lineas y diseno (flyers, posters).",
            Scale = 4,
            FileName = "4x-UltraSharp.fp16.onnx",
            DownloadUrl = $"{Repo}/4x-UltraSharp.fp16.onnx",
            SizeMB = 33.6,
            Category = "Nitido",
        },
        new ModelInfo
        {
            Id = "ultramix-smooth-4x",
            DisplayName = "4x UltraMix Smooth",
            Description = "x4 con resultado mas suave y natural. Bueno para retratos y fotos con ruido.",
            Scale = 4,
            FileName = "4x-UltraMix_Smooth.fp16.onnx",
            DownloadUrl = $"{Repo}/4x-UltraMix_Smooth.fp16.onnx",
            SizeMB = 33.6,
            Category = "Suave",
        },
        new ModelInfo
        {
            Id = "realesrgan-x2plus",
            DisplayName = "Real-ESRGAN x2plus",
            Description = "Modelo general x2. Para duplicar resolucion sin agrandar tanto el archivo.",
            Scale = 2,
            FileName = "RealESRGAN_x2plus.fp16.onnx",
            DownloadUrl = $"{Repo}/RealESRGAN_x2plus.fp16.onnx",
            SizeMB = 33.6,
            Category = "General",
        },
        new ModelInfo
        {
            Id = "bsrgan-x2",
            DisplayName = "BSRGAN x2",
            Description = "Restauracion x2 robusta frente a compresion y desenfoque.",
            Scale = 2,
            FileName = "BSRGANx2.fp16.onnx",
            DownloadUrl = $"{Repo}/BSRGANx2.fp16.onnx",
            SizeMB = 33.5,
            Category = "Restauracion",
        },
    };

    public static ModelInfo? FindById(string id) => All.FirstOrDefault(m => m.Id == id);

    public static ModelInfo Default => All.First(m => m.IsRecommended);
}
