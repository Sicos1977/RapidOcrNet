// Apache-2.0 license

using BenchmarkDotNet.Attributes;
using SkiaSharp;

namespace RapidOcrNet.Benchmarks;

/// <summary>
/// Steady-state inference cost when the three models do not all share one execution provider,
/// using <see cref="RapidOcrSessionOptions"/> (issue #51).
/// </summary>
/// <remarks>
/// <para>
/// The issue reports that on Apple Silicon the best layout was CoreML for the detector and
/// recognizer but CPU for the classifier: the classifier is a tiny graph run once per crop, so
/// an accelerator's per-dispatch overhead can cost more than it saves. The same question
/// applies to WebGPU, which is the accelerator these benchmarks have — hence
/// <see cref="WebGpu_CpuCls"/>, the issue's layout, against the two uniform ones.
/// </para>
/// <para>
/// <see cref="WebGpu_DetOnly"/> isolates the detector's share: it is the one large graph per
/// page, and the uniform-provider suite already showed it speeding up on its own.
/// </para>
/// <para>
/// Every arm fills all three slots from <see cref="ExecutionProviders.Create"/>, so graph
/// optimization and thread counts are the same everywhere and only the layout differs. Uses
/// the full pipeline with <see cref="RapidOcrOptions.PpocRv6"/>, which enables the classifier;
/// a run with <c>DoAngle = false</c> would make the classifier's placement moot.
/// </para>
/// </remarks>
[MemoryDiagnoser]
public class PerModelProviderBenchmarks
{
    #region Fields and Properties
    /// <summary>
    ///     Recognition options for the v6 models.
    /// </summary>
    private static readonly RapidOcrOptions SOptions = RapidOcrOptions.PpocRv6;

    /// <summary>
    ///     Layout using CPU for all models.
    /// </summary>
    private static readonly ProviderLayout SAllCpu = ProviderLayout.All(ExecutionProviderKind.Cpu);
    /// <summary>
    ///     Layout using WebGPU for all models.
    /// </summary>
    private static readonly ProviderLayout SAllWebGpu = ProviderLayout.All(ExecutionProviderKind.WebGpu);

    /// <summary>
    ///     Layout using CPU for classification and WebGPU for detection and recognition.
    /// </summary>
    private static readonly ProviderLayout SWebGpuCpuCls = new(
        ExecutionProviderKind.WebGpu, ExecutionProviderKind.Cpu, ExecutionProviderKind.WebGpu);

    /// <summary>
    ///     Layout using WebGPU only for detection.
    /// </summary>
    private static readonly ProviderLayout SWebGpuDetOnly = new(
        ExecutionProviderKind.WebGpu, ExecutionProviderKind.Cpu, ExecutionProviderKind.Cpu);

    /// <summary>
    ///     Loaded benchmark image.
    /// </summary>
    private SKBitmap? _bitmap;
    /// <summary>
    ///     OCR engine configured for the current provider layout.
    /// </summary>
    private RapidOcr? _ocr;

    /// <summary>
    ///     Which test image the case runs over. Set by BenchmarkDotNet.
    /// </summary>
    [ParamsSource(nameof(ImageNames))]
    public string Image { get; set; } = string.Empty;
    #endregion

    #region ImageNames
    /// <summary>
    ///     Returns the available benchmark image names.
    /// </summary>
    public static IEnumerable<string> ImageNames() => BenchmarkAssets.Images.Keys;
    #endregion

    #region SetupAllCpu
    /// <summary>
    ///     Prepares the benchmark with all models on CPU.
    /// </summary>
    [GlobalSetup(Target = nameof(AllCpu))]
    public void SetupAllCpu() => Setup(SAllCpu);
    #endregion

    #region SetupAllWebGpu
    /// <summary>
    ///     Prepares the benchmark with all models on WebGPU.
    /// </summary>
    [GlobalSetup(Target = nameof(AllWebGpu))]
    public void SetupAllWebGpu() => Setup(SAllWebGpu);
    #endregion

    #region SetupWebGpuCpuCls
    /// <summary>
    ///     Prepares the benchmark with CPU classification and WebGPU detection and recognition.
    /// </summary>
    [GlobalSetup(Target = nameof(WebGpu_CpuCls))]
    public void SetupWebGpuCpuCls() => Setup(SWebGpuCpuCls);
    #endregion

    #region SetupWebGpuDetOnly
    /// <summary>
    ///     Prepares the benchmark with WebGPU detection and CPU classification and recognition.
    /// </summary>
    [GlobalSetup(Target = nameof(WebGpu_DetOnly))]
    public void SetupWebGpuDetOnly() => Setup(SWebGpuDetOnly);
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

    #region AllCpu
    /// <summary>
    ///     Measures the pipeline with all models on CPU.
    /// </summary>
    [Benchmark(Baseline = true, Description = "all CPU")]
    public int AllCpu() => _ocr!.Detect(_bitmap!, SOptions).TextBlocks.Length;
    #endregion

    #region AllWebGpu
    /// <summary>
    ///     Measures the pipeline with all models on WebGPU.
    /// </summary>
    [Benchmark(Description = "all WebGPU")]
    public int AllWebGpu() => _ocr!.Detect(_bitmap!, SOptions).TextBlocks.Length;
    #endregion

    #region WebGpu_CpuCls
    /// <summary>
    ///     Measures the pipeline with CPU classification and WebGPU detection and recognition.
    /// </summary>
    [Benchmark(Description = "WebGPU det+rec, CPU cls")]
    public int WebGpu_CpuCls() => _ocr!.Detect(_bitmap!, SOptions).TextBlocks.Length;
    #endregion

    #region WebGpu_DetOnly
    /// <summary>
    ///     Measures the pipeline with WebGPU detection and CPU classification and recognition.
    /// </summary>
    [Benchmark(Description = "WebGPU det, CPU cls+rec")]
    public int WebGpu_DetOnly() => _ocr!.Detect(_bitmap!, SOptions).TextBlocks.Length;
    #endregion

    #region Setup
    /// <summary>
    ///     Loads the image and OCR models with the specified provider layout.
    /// </summary>
    private void Setup(ProviderLayout layout)
    {
        BenchmarkAssets.EnsureAvailable();

        if (layout.Uses(ExecutionProviderKind.WebGpu) && !ExecutionProviders.IsWebGpuAvailable(out var error))
        {
            throw new InvalidOperationException(
                $"WebGPU execution provider unavailable, refusing to report {layout} as a CPU-speed result: {error}");
        }

        _bitmap = BenchmarkAssets.LoadImage(Image);

        var ocr = new RapidOcr();
        using (var sessionOptions = ExecutionProviders.CreatePerModel(layout))
        {
            ocr.InitModels(BenchmarkAssets.PpocRv6Small, sessionOptions.Options);
        }

        _ocr = ocr;
    }
    #endregion
}
