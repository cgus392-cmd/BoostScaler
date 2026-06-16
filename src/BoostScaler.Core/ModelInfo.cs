namespace BoostScaler.Core;

/// <summary>
/// Descriptor de un modelo de super-resolucion descargable.
/// </summary>
public sealed record ModelInfo
{
    /// <summary>Identificador estable del modelo.</summary>
    public required string Id { get; init; }

    /// <summary>Nombre legible para la UI.</summary>
    public required string DisplayName { get; init; }

    /// <summary>Descripcion corta (para que se usa mejor).</summary>
    public required string Description { get; init; }

    /// <summary>Factor de escala del modelo (2 o 4).</summary>
    public required int Scale { get; init; }

    /// <summary>Nombre del archivo .onnx en disco.</summary>
    public required string FileName { get; init; }

    /// <summary>URL de descarga directa.</summary>
    public required string DownloadUrl { get; init; }

    /// <summary>Tamano aproximado en MB (para mostrar antes de descargar).</summary>
    public required double SizeMB { get; init; }

    /// <summary>Categoria/uso recomendado.</summary>
    public string Category { get; init; } = "General";

    /// <summary>Si es el modelo recomendado por defecto.</summary>
    public bool IsRecommended { get; init; }
}
