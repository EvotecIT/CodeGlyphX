---
title: Image Decoding - CodeGlyphX
description: Decode QR codes, barcodes, and matrix codes from supported image formats.
slug: decoding
collection: docs
layout: docs
---

{{< edit-link >}}

# Image Decoding

Use `QrImageDecoder` when only QR is expected, or `MicroQrDecoder` for direct Micro QR recognition. `SymbolScanner` provides one result model for all 65 physical formats, including matrix, linear, stacked, colour and postal symbols. The [capability matrix](/docs/symbol-capabilities/) records default recognition, explicit format selection, geometry and multiple-result support.

## Choose the decoding path

| Input you have | Path | What to check |
| --- | --- | --- |
| A sampled monochrome module grid or bar sequence | The format's module decoder, or `SymbolDecoder` | Select the correct physical format and preserve its framing. |
| Sampled Ultracode colour cells | `UltracodeDecoder` or `SymbolDecoder.Decode(UltracodeGrid)` | Preserve the palette; a monochrome `BitMatrix` loses the payload. |
| An image file or raw pixels | `SymbolScanner` | Check default selection, format hints, geometry and multiple-result support in the capability matrix. |
| An application identifier such as ISBN, HIBC or Swiss QR | Decode the physical carrier, then validate its application data | [Profiles and controls](/docs/barcode-profiles/) describe the identifier checks and returned metadata. |

Encoding support does not imply automatic recognition in every photo. All formats have image paths, but raw marks can require calibration and specialist samplers have documented geometry limits. Aztec Rune, Code One and Ultracode are included in the matrix; Ultracode scanning needs a colour image. Physical print output and readable text are covered separately by [fonts](/docs/fonts/) and [printing](/docs/printing/).


{{< cgx-figure id="decoding" caption="Three inputs passed to SymbolScanner.Scan with ScanOptions.Balanced: QR artwork from the home page, a Data Matrix label and a Code 128 carton label. Each line is the scanner's result." >}}

## QR-only decoding

```csharp
using CodeGlyphX;

byte[] image = File.ReadAllBytes("qrcode.png");
var imageOptions = ImageDecodeOptions.Strict(
    maxBytes: 8 * 1024 * 1024,
    maxPixels: 8_000_000,
    maxDimension: 1600);
var qrOptions = QrPixelDecodeOptions.Screen(
    budgetMilliseconds: 500,
    maxDimension: 1600);

if (QrImageDecoder.TryDecodeImage(image, imageOptions, qrOptions, out var decoded)) {
    Console.WriteLine(decoded.Text);
}
```

## Unified decoding

```csharp
var options = new ScanOptions {
    Formats = new[] { SymbolFormat.QrCode, SymbolFormat.MicroQrCode, SymbolFormat.DataMatrix, SymbolFormat.Code128 },
    TimeoutMilliseconds = 750,
    Qr = QrPixelDecodeOptions.Screen(budgetMilliseconds: 500, maxDimension: 1600),
    Image = ImageDecodeOptions.Strict(
        maxBytes: 8 * 1024 * 1024,
        maxPixels: 8_000_000,
        maxDimension: 1600)
};

var scan = SymbolScanner.Scan(image, options);
foreach (var symbol in scan.Symbols) {
    Console.WriteLine($"{symbol.Format}: {symbol.Text}");
}
```

`TimeoutMilliseconds` covers compressed-image decoding, pixel conversion, and the complete recognition sequence. Cancellation and decoder budgets remain cooperative rather than hard real-time limits. Unknown requested formats are returned in `ScanResult.UnsupportedFormats`.

The default total deadline is 500 ms, whether options are omitted or created with `new ScanOptions()`. Set `TimeoutMilliseconds = 0` explicitly to disable the total deadline. Choose a longer deadline when scanning large images or requesting more recognition attempts.

Null or empty `Formats` uses the catalogue's default image formats, exposed by `SymbolCapability.IsDefaultScanFormat`. Pharmacode and PatchCode are excluded from this automatic selection because their patterns can match unrelated content. Request them explicitly when expected:

```csharp
var pharmacodeScan = SymbolScanner.Scan(image, new ScanOptions {
    Formats = new[] { SymbolFormat.Pharmacode },
    TimeoutMilliseconds = 1000
});
```

Two-track Pharmacode, FIM, DAFT, Flattermarken and KIX also require explicit format selection. These raw or unchecked patterns cannot reliably identify themselves among arbitrary image content. Unchecked marks can have more than one valid reading orientation.

Flattermarken additionally requires its known cell-aligned data area. Each digit has nine columns, and completely white cells represent zero. Supply that area without quiet zones or captions:

```csharp
var marks = SymbolScanner.Scan(image, new ScanOptions {
    Formats = new[] { SymbolFormat.Flattermarken },
    Region = new ImageRegion(x, y, dataWidth, dataHeight),
    SamplingGrid = new ImageSamplingGrid(columns: digitCount * 9, rows: 1)
});
```

`SamplingGrid` requires exactly one selected format. Its `rotationDegrees` argument supplies a known clockwise rotation of 0, 90, 180 or 270 degrees. Use calibration for orientation-ambiguous DAFT, KIX or Pharmacode marks, and for DAFT sequences whose bars do not establish the full state height. It cannot restore blank data cells already removed by cropping.

Raw camera and interop buffers use the same scanner without a compressed-image codec:

```csharp
var frame = new ImageFrame(pixels, width, height, stride, PixelFormat.Gray8);
var scan = SymbolScanner.Scan(frame, new ScanOptions {
    Formats = new[] { SymbolFormat.QrCode, SymbolFormat.DataMatrix },
    Region = new ImageRegion(0, 0, width, height)
});
```

## Streams and async file input

Stream scans consume the remaining input from its current position. Set `Position = 0` before scanning the same stream again.

```csharp
using var stream = File.OpenRead("barcode.png");
var scan = SymbolScanner.Scan(stream, ScanOptions.Balanced(2000));
foreach (var symbol in scan.Symbols) {
    Console.WriteLine(symbol.Text);
}

var fileScan = await SymbolScanner.ScanFileAsync("barcode.png", ScanOptions.Balanced(2000));
```

`Status == Success` means at least one result exists. Inspect `CompletionReason` for `Completed`, `SymbolLimitReached`, `Cancelled` or `DeadlineExceeded`; results remain available when the scan stops early. `Metadata` holds typed family information, while `HasRawBytes` indicates whether the decoder recovered an exact byte payload.

## Multiple results

```csharp
var scan = SymbolScanner.Scan(image, new ScanOptions {
    Formats = new[] { SymbolFormat.QrCode },
    MaxSymbols = 16,
    EnableTileScan = true,
    TileGrid = 3,
    Qr = QrPixelDecodeOptions.Robust().WithTileScan(enabled: true, tileGrid: 3)
});

foreach (var symbol in scan.Symbols) {
    Console.WriteLine($"{symbol.Format}: {symbol.Text}");
}
```

`EnableTileScan` also enables bounded overlapping retries for Data Matrix, PDF417 and Aztec. These retries can find symbols in separate tiles; they do not guarantee exhaustive recognition of arbitrary layouts. `MaxSymbols` and the total deadline apply across all families and tiles.

## Supported raster inputs

PNG, JPEG, WebP, BMP, GIF, TIFF, PPM/PGM/PBM/PAM, TGA, ICO/CUR, XBM, and XPM are handled by the managed image reader. PSD and PDF have narrower documented decode paths.

## Resource-limit semantics

- `MaxBytes` and `MaxPixels`: `null` inherits the corresponding `ImageReader` global; `0` disables that per-call limit.
- `MaxDecodedBytes`: limits individual decoded pixel or raster working buffers and retained animation frame pixels. It excludes encoded input copies and codec metadata, so it is not a cap on total process memory. `null` inherits the `ImageReader` global; `0` disables this limit.
- `MaxDimension`: validates the original image first and then resizes the single-image RGBA output. Recognition uses only the resized pixels and does not retry at the original resolution. It does not reduce codec peak memory.
- `RecognitionBudgetMilliseconds`: cooperatively limits specialist symbol recognition after raster decoding; it does not time the codec. Use `ScanOptions.TimeoutMilliseconds` for one deadline across image decoding and all selected scanner families.
- Animation frame, duration, and per-frame pixel limits follow the same `null`/`0`/positive inheritance model.

Negative limit values throw `ArgumentOutOfRangeException` when assigning properties or calling the `Screen`, `Guarded` and `Strict` factories. Use zero where the documented intent is to disable a limit.

## Known limits

- AVIF, HEIC, and JPEG 2000 are not supported.
- `ImageReader.DecodeRgba32` returns the first GIF/WebP frame. Use the animation APIs for multiple frames.
- Unsupported VP8 WebP animation interframes fail; CodeGlyphX does not substitute transparent or repeated pixels.
- `ImageReader.DecodeRgba32` returns the first TIFF page. Use the TIFF page APIs for multi-page input.
- PDF decode is limited to supported embedded JPEG/Flate image cases; PostScript requires external rasterization.
- The `netstandard2.0` and `net472` QR pixel fallback is intended for clean/generated images. Use `net10.0` or newer for the full screenshot and stylized-code pipeline.

## Optional external corpora

The repository keeps downloaded image and barcode corpora out of Git. Fetch them before the extended sample tests:

```powershell
pwsh Build/Download-ImageSamples.ps1
pwsh Build/Download-ExternalSamples.ps1
```

## Diagnostics

```csharp
var scan = SymbolScanner.Scan(image, ScanOptions.Balanced(2000));
Console.WriteLine(scan.Status);
Console.WriteLine(scan.CompletionReason);
Console.WriteLine(scan.Failure);
```

Use a specialist decoder when its detailed attempt diagnostics are required. A scan's search region records where recognition ran; only formats flagged with `ReportsGeometry` provide measured symbol geometry.
