using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Png;
using SixLabors.ImageSharp.PixelFormats;

namespace BoostScaler.Core;

/// <summary>
/// Configuracion del proveedor en linea (compatible con la API de Replicate,
/// que hospeda Real-ESRGAN). El usuario aporta su propio token.
/// </summary>
public sealed record OnlineProviderConfig
{
    /// <summary>Token / API key del servicio (Replicate).</summary>
    public string ApiToken { get; init; } = "";

    /// <summary>Hash de version del modelo en Replicate (nightmareai/real-esrgan).</summary>
    public string ModelVersion { get; init; } = "f121d640bd286e1fdc67f9799164c1d5be36ff74576ee11c803ae5b665dd46aa";

    /// <summary>Endpoint base de la API.</summary>
    public string BaseUrl { get; init; } = "https://api.replicate.com/v1";

    /// <summary>Factor de escala solicitado.</summary>
    public int Scale { get; init; } = 4;
}

/// <summary>
/// Proveedor en linea: envia la imagen a una API en la nube (Replicate / Real-ESRGAN),
/// espera el resultado y lo descarga. No requiere GPU local, pero si conexion y token.
/// </summary>
public sealed class OnlineUpscaleProvider : IUpscaleProvider
{
    private readonly HttpClient _http;
    private readonly OnlineProviderConfig _config;

    public OnlineUpscaleProvider(OnlineProviderConfig config, HttpClient? http = null)
    {
        if (string.IsNullOrWhiteSpace(config.ApiToken))
            throw new InvalidOperationException("Falta el token de la API en linea. Configuralo en Ajustes.");

        _config = config;
        _http = http ?? new HttpClient();
        _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", config.ApiToken);
    }

    public string Name => "En linea · Replicate";

    public int Scale => _config.Scale;

    public async Task<Image<Rgb24>> UpscaleAsync(
        Image<Rgb24> source,
        IProgress<double>? progress = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(source);
        progress?.Report(0.02);

        // 1) Codificar la imagen como data URI PNG.
        string dataUri = await ToDataUriAsync(source, cancellationToken).ConfigureAwait(false);
        progress?.Report(0.1);

        // 2) Crear la prediccion.
        var payload = new
        {
            version = _config.ModelVersion,
            input = new { image = dataUri, scale = _config.Scale, face_enhance = false }
        };

        using var createResp = await _http.PostAsJsonAsync(
            $"{_config.BaseUrl}/predictions", payload, cancellationToken).ConfigureAwait(false);
        await EnsureSuccessAsync(createResp, cancellationToken).ConfigureAwait(false);

        using var createDoc = JsonDocument.Parse(
            await createResp.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false));
        string getUrl = createDoc.RootElement.GetProperty("urls").GetProperty("get").GetString()!;

        // 3) Sondear hasta terminar.
        string? outputUrl = null;
        for (int poll = 0; poll < 600; poll++) // ~5 min max (500ms * 600)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await Task.Delay(500, cancellationToken).ConfigureAwait(false);

            using var pollResp = await _http.GetAsync(getUrl, cancellationToken).ConfigureAwait(false);
            await EnsureSuccessAsync(pollResp, cancellationToken).ConfigureAwait(false);
            using var doc = JsonDocument.Parse(
                await pollResp.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false));

            string status = doc.RootElement.GetProperty("status").GetString() ?? "";
            progress?.Report(Math.Min(0.9, 0.1 + poll * 0.01));

            if (status is "succeeded")
            {
                outputUrl = ExtractOutputUrl(doc.RootElement);
                break;
            }
            if (status is "failed" or "canceled")
            {
                string err = doc.RootElement.TryGetProperty("error", out var e) ? e.ToString() : status;
                throw new InvalidOperationException($"El servicio en linea fallo: {err}");
            }
        }

        if (outputUrl is null)
            throw new TimeoutException("La operacion en linea no termino a tiempo.");

        // 4) Descargar el resultado.
        progress?.Report(0.95);
        byte[] bytes = await _http.GetByteArrayAsync(outputUrl, cancellationToken).ConfigureAwait(false);
        var result = Image.Load<Rgb24>(bytes);
        progress?.Report(1.0);
        return result;
    }

    private static string ExtractOutputUrl(JsonElement root)
    {
        if (!root.TryGetProperty("output", out var output))
            throw new InvalidOperationException("La respuesta no contiene salida.");

        return output.ValueKind switch
        {
            JsonValueKind.String => output.GetString()!,
            JsonValueKind.Array when output.GetArrayLength() > 0 => output[0].GetString()!,
            _ => throw new InvalidOperationException("Formato de salida no reconocido.")
        };
    }

    private static async Task<string> ToDataUriAsync(Image<Rgb24> img, CancellationToken ct)
    {
        using var ms = new MemoryStream();
        await img.SaveAsync(ms, new PngEncoder(), ct).ConfigureAwait(false);
        return "data:image/png;base64," + Convert.ToBase64String(ms.ToArray());
    }

    private static async Task EnsureSuccessAsync(HttpResponseMessage resp, CancellationToken ct)
    {
        if (resp.IsSuccessStatusCode) return;
        string body = await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
        throw new HttpRequestException($"API en linea {(int)resp.StatusCode}: {body}");
    }

    public void Dispose() => _http.Dispose();
}
