// Apache-2.0 license

using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Configs;
using Microsoft.ML.OnnxRuntime;
using SkiaSharp;

namespace RapidOcrNet.Benchmarks;

/// <summary>
/// Effect of <see cref="RapidOcrOptions.RecMaxDegreeOfParallelism"/> on a text-dense page,
/// under both execution providers.
/// </summary>
/// <remarks>
/// <para>
/// The pipeline benchmarks showed the dense page gaining least from WebGPU (2.6x, against 8x
/// on a page with three lines) because the recognizer ran one crop per inference — 106 tiny
/// dispatches, where per-dispatch overhead and un-overlapped CPU work dominate. This suite
/// measures what running those inferences concurrently recovers.
/// </para>
/// <para>
/// Unlike batching crops into one padded inference, concurrency does not change the model
/// input, so the recognized text, character scores and word boxes are identical at every
/// value here. The only axis is time.
/// </para>
/// <para>
/// BenchmarkDotNet puts each <c>[Params]</c> value in its own logical group, so there is no
/// baseline to ratio against across the parallelism axis — read the absolute <c>Mean</c>
/// down each category and compare rows. The categories keep CPU and WebGPU apart.
/// </para>
/// </remarks>
[MemoryDiagnoser]
[CategoriesColumn]
[GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByCategory)]
public class RecognizerParallelBenchmarks
{
    #region Fields and Properties
    /// <summary>
    ///     Category for CPU benchmark results.
    /// </summary>
    internal const string Cpu = "CPU";
    /// <summary>
    ///     Category for WebGPU benchmark results.
    /// </summary>
    internal const string WebGpu = "WebGPU";

    // ~106 detected blocks, so recognition dominates and there is something to overlap. A
    // three-line image would finish before the thread pool had spun up.
    /// <summary>
    ///     Image used to measure a text-dense workload.
    /// </summary>
    private const string DenseImage = "2108.11480_1.png";

    /// <summary>
    ///     Loaded benchmark image.
    /// </summary>
    private SKBitmap? _bitmap;
    /// <summary>
    ///     OCR engine configured for the current provider.
    /// </summary>
    private RapidOcr? _ocr;
    /// <summary>
    ///     Recognition options for the current parallelism setting.
    /// </summary>
    private RapidOcrOptions _options = RapidOcrOptions.PpocRv6;

    /// <summary>
    ///     Concurrent recognizer inferences. 1 is the legacy serial path.
    /// </summary>
    [Params(1, 2, 4, 8, 16)]
    public int Dop { get; set; }
    #endregion

    #region SetupCpu
    /// <summary>
    ///     Prepares the benchmark with the CPU provider.
    /// </summary>
    [GlobalSetup(Target = nameof(Cpu_Recognize))]
    public void SetupCpu() => Setup(ExecutionProviderKind.Cpu);
    #endregion

    #region SetupWebGpu
    /// <summary>
    ///     Prepares the benchmark with the WebGPU provider.
    /// </summary>
    [GlobalSetup(Target = nameof(WebGpu_Recognize))]
    public void SetupWebGpu() => Setup(ExecutionProviderKind.WebGpu);
    #endregion

    #region Cleanup
    /// <summary>
    ///     Disposes the benchmark engine and image.
    /// </summary>
    [GlobalCleanup]
    public void Cleanup()
    {
        _ocr?.Dispose();
        _bitmap?.Dispose();
    }
    #endregion

    #region Cpu_Recognize
    /// <summary>
    ///     Measures recognition using the CPU provider.
    /// </summary>
    [BenchmarkCategory(Cpu)]
    [Benchmark]
    public int Cpu_Recognize() => _ocr!.Detect(_bitmap!, _options).TextBlocks.Length;
    #endregion

    #region WebGpu_Recognize
    /// <summary>
    ///     Measures recognition using the WebGPU provider.
    /// </summary>
    [BenchmarkCategory(WebGpu)]
    [Benchmark]
    public int WebGpu_Recognize() => _ocr!.Detect(_bitmap!, _options).TextBlocks.Length;
    #endregion

    #region Setup
    /// <summary>
    ///     Loads the image and OCR models for the requested execution provider.
    /// </summary>
    private void Setup(ExecutionProviderKind kind)
    {
        BenchmarkAssets.EnsureAvailable();

        if (kind == ExecutionProviderKind.WebGpu && !ExecutionProviders.IsWebGpuAvailable(out var error))
        {
            throw new InvalidOperationException($"WebGPU execution provider unavailable: {error}");
        }

        _options = RapidOcrOptions.PpocRv6 with { RecMaxDegreeOfParallelism = Dop };
        _bitmap = BenchmarkAssets.LoadImage(DenseImage);

        var ocr = new RapidOcr();
        using (var sessionOptions = ExecutionProviders.Create(kind))
        {
            ocr.InitModels(BenchmarkAssets.PpocRv6Small, sessionOptions);
        }

        _ocr = ocr;
    }
    #endregion
}
