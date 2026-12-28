using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Jobs;
using CodeGlyphX.Rendering;
#if COMPARE_ZXING
using ZXing;
#endif
#if COMPARE_BARCODER
using Barcoder.Code39;
#endif

namespace CodeGlyphX.Benchmarks;

#if BENCH_QUICK
[SimpleJob(RuntimeMoniker.Net10_0, warmupCount: 1, iterationCount: 3, invocationCount: 1)]
#else
[SimpleJob(RuntimeMoniker.Net10_0)]
#endif
[MemoryDiagnoser]
[RankColumn]
public class Code39CompareBenchmarks
{
    private const string Code39Text = "HELLO-123";
    private readonly BarcodeOptions _options = new();
#if COMPARE_ZXING
    private int _widthPx;
    private int _heightPx;
    private BarcodeWriterGeneric _zxingWriter = null!;
#endif

#if COMPARE_BARCODER
    private ManagedBarcodeRenderer _barcoderRenderer = null!;
#endif

    [GlobalSetup]
    public void Setup()
    {
#if COMPARE_ZXING
        _widthPx = CompareBenchmarkHelpers.BarcodeWidthPx(BarcodeType.Code39, Code39Text, _options);
        _heightPx = CompareBenchmarkHelpers.BarcodeHeightPx(_options);
        _zxingWriter = new BarcodeWriterGeneric
        {
            Format = BarcodeFormat.CODE_39,
            Options = CompareBenchmarkHelpers.CreateZxingOptions(_widthPx, _heightPx, _options.QuietZone)
        };
#endif

#if COMPARE_BARCODER
        _barcoderRenderer = CompareBenchmarkHelpers.CreateBarcoderBarcodeRenderer(_options);
#endif
    }

    [Benchmark(Baseline = true, Description = "CodeGlyphX Code39 PNG")]
    public byte[] CodeGlyphX_Code39_Png()
    {
        return Barcode.Render(SymbolFormat.Code39, Code39Text, OutputFormat.Png, _options).ToArray();
    }

#if COMPARE_ZXING
    [Benchmark(Description = "ZXing.Net Code39 PNG")]
    public byte[] ZXing_Code39_Png()
    {
        return CompareBenchmarkHelpers.EncodeZxingPng(_zxingWriter, Code39Text);
    }
#endif

#if COMPARE_BARCODER
    [Benchmark(Description = "Barcoder Code39 PNG")]
    public byte[] Barcoder_Code39_Png()
    {
        var barcode = Code39Encoder.Encode(Code39Text, includeChecksum: true, fullAsciiMode: false);
        return _barcoderRenderer.Render(barcode);
    }
#endif
}
