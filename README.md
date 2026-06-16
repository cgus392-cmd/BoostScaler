<div align="center">

# BoostScaler

**Mejora la calidad de tus imágenes con IA de super-resolución — en tu equipo o en línea.**

*by CG LABS*

</div>

---

BoostScaler es una aplicación de escritorio para Windows que amplía imágenes y recupera
detalle usando modelos de super-resolución (familia Real-ESRGAN / ESRGAN). Está pensada
para fotos, pósters y flyers, y funciona **de forma local y gratuita** en tu GPU, sin
créditos ni suscripciones.

## Características

- 🖼️ **Reescalado con IA** hasta x4 con modelos de super-resolución.
- ⚡ **Aceleración por GPU (DirectML)** — funciona con tarjetas dedicadas **y gráficas
  integradas**; si no hay una GPU compatible, procesa en CPU (más lento).
- ☁️ **Modo local o en línea** — procesa sin conexión, o usa una API en la nube opcional.
- 📦 **Gestor de modelos** integrado: descarga los modelos que necesites bajo demanda.
- 🔍 **Comparador antes/después** con control deslizante.
- 💾 Exporta a **PNG, JPG o WEBP**.
- 🎨 Interfaz **WinUI 3 / Fluent**, que sigue el tema y el color de acento de Windows.

## Requisitos

- Windows 10 (1809+) o Windows 11.
- Para aceleración por GPU: una tarjeta compatible con DirectX 12 (la mayoría de las GPU
  dedicadas e integradas modernas). Sin ella, el procesamiento se hace por CPU.

## Uso

1. En **Modelos**, descarga al menos un modelo (se recomienda *Real-ESRGAN x4plus*).
2. En **Reescalar**, carga una imagen (arrastrándola o desde el selector).
3. Elige el modelo y el modo (Local o En línea) y pulsa **Mejorar**.
4. Compara el resultado con el control deslizante y guárdalo.

El modo en línea usa la API de Replicate y requiere un token propio, que se configura en
**Ajustes**. El modo local no necesita ninguna cuenta ni conexión.

## Compilar desde el código

Requiere el **.NET SDK 10** y la carga de plantillas de **Windows App SDK**.

```powershell
dotnet build BoostScaler.slnx -c Debug -p:Platform=x64
dotnet run --project src/BoostScaler.App/BoostScaler.App.csproj -c Debug -p:Platform=x64
```

## Arquitectura

| Proyecto | Descripción |
|---|---|
| `src/BoostScaler.App` | Interfaz WinUI 3 (Fluent). |
| `src/BoostScaler.Core` | Motor: ONNX Runtime + DirectML, tiling, gestor de modelos y proveedores (local/online). |
| `tools/BoostScaler.Tool` | Utilidad de consola para diagnóstico y pruebas. |
| `tests/BoostScaler.Core.Tests` | Pruebas del núcleo. |

## Tecnologías

WinUI 3 / Windows App SDK · ONNX Runtime + DirectML · Real-ESRGAN y modelos ESRGAN ·
SixLabors.ImageSharp.

## Licencia y créditos

Hecho por **CG LABS**. Los modelos descargables conservan sus respectivas licencias de
origen. Contacto: cgus392@gmail.com
