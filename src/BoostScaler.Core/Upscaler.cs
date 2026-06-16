using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;

namespace BoostScaler.Core;

/// <summary>
/// Motor de super-resolucion de BoostScaler. Envuelve un modelo ONNX (Real-ESRGAN
/// y similares: entrada NCHW float32 en rango [0,1], salida xN) ejecutado con
/// DirectML sobre la GPU. Procesa la imagen por tiles con solape para no agotar
/// la VRAM y evitar costuras entre bloques.
/// </summary>
public sealed class Upscaler : IDisposable
{
    private readonly InferenceSession _session;
    private readonly string _inputName;
    private readonly string _outputName;

    /// <summary>Factor de escala del modelo (p. ej. 4 para x4plus).</summary>
    public int Scale { get; }

    /// <summary>Lado del tile base (sin solape), en pixeles de entrada.</summary>
    public int TileSize { get; }

    /// <summary>Solape en pixeles a cada lado del tile, para fundir bordes.</summary>
    public int Overlap { get; }

    /// <summary>Proveedor de ejecucion realmente activo ("DirectML" o "CPU").</summary>
    public string Provider { get; }

    public Upscaler(string modelPath, int scale = 4, int tileSize = 256, int overlap = 16, bool useDirectML = true)
    {
        if (!File.Exists(modelPath))
            throw new FileNotFoundException("No se encontro el modelo ONNX.", modelPath);
        if (scale < 1) throw new ArgumentOutOfRangeException(nameof(scale));
        if (tileSize < 16) throw new ArgumentOutOfRangeException(nameof(tileSize));
        if (overlap < 0 || overlap >= tileSize) throw new ArgumentOutOfRangeException(nameof(overlap));

        Scale = scale;
        TileSize = tileSize;
        Overlap = overlap;

        var options = new SessionOptions
        {
            GraphOptimizationLevel = GraphOptimizationLevel.ORT_ENABLE_ALL
        };
        string provider = "CPU";
        if (useDirectML)
        {
            try
            {
                // DirectML no es compatible con mem pattern; lo desactivamos.
                options.EnableMemoryPattern = false;
                options.ExecutionMode = ExecutionMode.ORT_SEQUENTIAL;
                options.AppendExecutionProvider_DML(0);
                provider = "DirectML";
            }
            catch
            {
                // Sin GPU compatible: caemos a CPU silenciosamente.
            }
        }
        Provider = provider;

        _session = new InferenceSession(modelPath, options);
        _inputName = _session.InputMetadata.Keys.First();
        _outputName = _session.OutputMetadata.Keys.First();
    }

    /// <summary>
    /// Reescala una imagen. Devuelve una nueva imagen de tamano (W*Scale, H*Scale).
    /// <paramref name="progress"/> recibe el avance en [0,1].
    /// </summary>
    public Image<Rgb24> Upscale(Image<Rgb24> source, IProgress<double>? progress = null, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(source);

        int w = source.Width, h = source.Height;
        var dst = new Image<Rgb24>(w * Scale, h * Scale);

        int step = TileSize;
        int tilesX = (w + step - 1) / step;
        int tilesY = (h + step - 1) / step;
        int total = tilesX * tilesY;
        int done = 0;

        for (int ty = 0; ty < tilesY; ty++)
        {
            for (int tx = 0; tx < tilesX; tx++)
            {
                ct.ThrowIfCancellationRequested();

                // Region "nucleo" del tile (lo que realmente escribimos en la salida).
                int x0 = tx * step;
                int y0 = ty * step;
                int cw = Math.Min(step, w - x0);
                int ch = Math.Min(step, h - y0);

                // Region con solape (recortada a los limites de la imagen).
                int px0 = Math.Max(0, x0 - Overlap);
                int py0 = Math.Max(0, y0 - Overlap);
                int px1 = Math.Min(w, x0 + cw + Overlap);
                int py1 = Math.Min(h, y0 + ch + Overlap);
                int pw = px1 - px0;
                int ph = py1 - py0;

                using var padded = source.Clone(c => c.Crop(new Rectangle(px0, py0, pw, ph)));
                var inputTensor = ToTensor(padded);

                var inputs = new List<NamedOnnxValue>
                {
                    NamedOnnxValue.CreateFromTensor(_inputName, inputTensor)
                };
                using var results = _session.Run(inputs);
                var output = results.First(r => r.Name == _outputName).AsTensor<float>();

                using var outImg = ToImage(output);

                // Recortamos del tile escalado solo el nucleo (descartando el solape)
                // y lo pegamos en su sitio del lienzo final.
                int offX = (x0 - px0) * Scale;
                int offY = (y0 - py0) * Scale;
                var coreRect = new Rectangle(offX, offY, cw * Scale, ch * Scale);
                using var core = outImg.Clone(c => c.Crop(coreRect));
                dst.Mutate(c => c.DrawImage(core, new Point(x0 * Scale, y0 * Scale), 1f));

                progress?.Report(++done / (double)total);
            }
        }

        return dst;
    }

    private static DenseTensor<float> ToTensor(Image<Rgb24> img)
    {
        int w = img.Width, h = img.Height;
        var t = new DenseTensor<float>(new[] { 1, 3, h, w });
        Memory<float> mem = t.Buffer;
        int plane = h * w;
        img.ProcessPixelRows(acc =>
        {
            Span<float> buf = mem.Span;
            for (int y = 0; y < h; y++)
            {
                Span<Rgb24> row = acc.GetRowSpan(y);
                int rowOff = y * w;
                for (int x = 0; x < w; x++)
                {
                    Rgb24 p = row[x];
                    int idx = rowOff + x;
                    buf[idx] = p.R / 255f;                 // canal R
                    buf[plane + idx] = p.G / 255f;         // canal G
                    buf[2 * plane + idx] = p.B / 255f;     // canal B
                }
            }
        });
        return t;
    }

    private static Image<Rgb24> ToImage(Tensor<float> t)
    {
        int h = t.Dimensions[2];
        int w = t.Dimensions[3];
        int plane = h * w;
        // DenseTensor expone su buffer contiguo; lo usamos directo para velocidad.
        var dense = (DenseTensor<float>)t;
        ReadOnlyMemory<float> mem = dense.Buffer;

        var img = new Image<Rgb24>(w, h);
        img.ProcessPixelRows(acc =>
        {
            ReadOnlySpan<float> buf = mem.Span;
            for (int y = 0; y < h; y++)
            {
                Span<Rgb24> row = acc.GetRowSpan(y);
                int rowOff = y * w;
                for (int x = 0; x < w; x++)
                {
                    int idx = rowOff + x;
                    row[x] = new Rgb24(
                        ToByte(buf[idx]),
                        ToByte(buf[plane + idx]),
                        ToByte(buf[2 * plane + idx]));
                }
            }
        });
        return img;
    }

    private static byte ToByte(float v) => (byte)Math.Clamp(v * 255f + 0.5f, 0f, 255f);

    public void Dispose() => _session.Dispose();
}
