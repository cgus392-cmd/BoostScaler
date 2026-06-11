using System.Diagnostics;
using BoostScaler.Core;
using Microsoft.ML.OnnxRuntime;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

// Harness de diagnostico / pruebas de BoostScaler.
//   inspect  <modelo.onnx>                         -> proveedores y shapes
//   run      <modelo.onnx> <entrada> <salida> [tile] [overlap]
//   selftest <modelo.onnx>                         -> genera imagen sintetica y la reescala

if (args.Length == 0)
{
    PrintUsage();
    return 1;
}

switch (args[0])
{
    case "inspect" when args.Length >= 2:
        return Inspect(args[1]);
    case "run" when args.Length >= 4:
        return Run(args[1], args[2], args[3],
                   args.Length >= 5 ? int.Parse(args[4]) : 256,
                   args.Length >= 6 ? int.Parse(args[5]) : 16);
    case "selftest" when args.Length >= 2:
        return SelfTest(args[1]);
    default:
        PrintUsage();
        return 1;
}

static void PrintUsage()
{
    Console.WriteLine("Uso:");
    Console.WriteLine("  inspect  <modelo.onnx>");
    Console.WriteLine("  run      <modelo.onnx> <entrada> <salida> [tile] [overlap]");
    Console.WriteLine("  selftest <modelo.onnx>");
}

static int Inspect(string modelPath)
{
    if (!File.Exists(modelPath)) { Console.WriteLine($"ERROR: no existe {modelPath}"); return 1; }

    Console.WriteLine("== ONNX Runtime ==");
    Console.WriteLine("Proveedores: " + string.Join(", ", OrtEnv.Instance().GetAvailableProviders()));
    Console.WriteLine($"\n== Cargando {modelPath} ==");

    using var options = new SessionOptions();
    try { options.AppendExecutionProvider_DML(0); Console.WriteLine("DirectML EP OK"); }
    catch (Exception ex) { Console.WriteLine($"DirectML no disponible ({ex.Message}); CPU."); }

    var sw = Stopwatch.StartNew();
    using var session = new InferenceSession(modelPath, options);
    sw.Stop();
    Console.WriteLine($"Sesion creada en {sw.ElapsedMilliseconds} ms\n");

    Console.WriteLine("ENTRADAS:");
    foreach (var kv in session.InputMetadata) PrintMeta(kv.Key, kv.Value);
    Console.WriteLine("SALIDAS:");
    foreach (var kv in session.OutputMetadata) PrintMeta(kv.Key, kv.Value);
    return 0;

    static void PrintMeta(string name, NodeMetadata m)
    {
        string dims = string.Join(", ", m.Dimensions.Select(d => d < 0 ? "dyn" : d.ToString()));
        Console.WriteLine($"  {name}: {m.ElementDataType} [{dims}]");
    }
}

static int Run(string modelPath, string inPath, string outPath, int tile, int overlap)
{
    if (!File.Exists(inPath)) { Console.WriteLine($"ERROR: no existe {inPath}"); return 1; }

    using var src = Image.Load<Rgb24>(inPath);
    Console.WriteLine($"Entrada: {src.Width}x{src.Height}  | tile={tile} overlap={overlap}");

    var loadSw = Stopwatch.StartNew();
    using var up = new Upscaler(modelPath, scale: 4, tileSize: tile, overlap: overlap);
    loadSw.Stop();
    Console.WriteLine($"Motor listo ({up.Provider}) en {loadSw.ElapsedMilliseconds} ms");

    int lastPct = -1;
    var progress = new Progress<double>(p =>
    {
        int pct = (int)(p * 100);
        if (pct != lastPct) { lastPct = pct; Console.Write($"\rProcesando... {pct,3}%"); }
    });

    var sw = Stopwatch.StartNew();
    using var result = up.Upscale(src, progress);
    sw.Stop();
    Console.WriteLine($"\nReescalado a {result.Width}x{result.Height} en {sw.Elapsed.TotalSeconds:F1} s");

    result.Save(outPath);
    Console.WriteLine($"Guardado: {outPath}");
    return 0;
}

static int SelfTest(string modelPath)
{
    // Imagen sintetica: degradado + cuadricula + bloques, para ver bordes/nitidez.
    const int w = 96, h = 64;
    using var img = new Image<Rgb24>(w, h);
    for (int y = 0; y < h; y++)
    {
        for (int x = 0; x < w; x++)
        {
            bool grid = (x % 8 == 0) || (y % 8 == 0);
            bool block = x >= 10 && x < 22 && y >= 10 && y < 16;
            bool dot = ((x - 48) * (x - 48) + (y - 32) * (y - 32)) < 144;
            img[x, y] = block ? new Rgb24(0, 0, 0)
                      : dot ? new Rgb24(255, 255, 255)
                      : grid ? new Rgb24(40, 40, 40)
                      : new Rgb24((byte)(x * 255 / w), (byte)(y * 255 / h), 128);
        }
    }
    Directory.CreateDirectory("models");
    img.Save("models/_selftest_in.png");
    Console.WriteLine("Generada imagen sintetica 96x64 -> models/_selftest_in.png");

    return Run(modelPath, "models/_selftest_in.png", "models/_selftest_out.png", 256, 16);
}
