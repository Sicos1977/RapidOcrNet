// Apache-2.0 license

using BenchmarkDotNet.Attributes;
using Microsoft.ML.OnnxRuntime.Tensors;
using SkiaSharp;

namespace RapidOcrNet.Benchmarks;

/// <summary>
/// Same question as <see cref="CtcDecodingBenchmarks"/> (GitHub issue #49), applied to
/// <see cref="OcrUtils.SubtractMeanNormalize"/>: that method builds the input tensor for
/// every single detector, classifier and recognizer inference, one <c>inputTensor[index, ch,
/// r, c] = value</c> multi-dimensional <see cref="Tensor{T}"/> write per pixel per channel -
/// the write-side mirror of the read-side problem the issue describes. Unlike the CTC decode
/// loop, this path runs on <i>every</i> inference regardless of dictionary size, so a large
/// detector input (the pipeline benchmarks' "en.jpg" case feeds the detector ~3956x736) can
/// touch this loop ~8.7M times for one page.
/// </summary>
/// <remarks>
/// <c>Cols</c>/<c>Rows</c> cover a recognizer-crop-sized input (320x48, matching
/// <c>CrnnDstHeight</c>) and a detector-page-sized input (3956x736, from
/// <see cref="OcrPipelineBenchmarks"/>'s "en.jpg" case comment). Only <c>Bgra8888</c> is
/// benchmarked - the color type <c>SKBitmap.Resize</c> actually produces on this platform for
/// the images this library decodes - since all three color-type branches share the same
/// indexer-vs-buffer difference.
/// </remarks>
[MemoryDiagnoser]
public class NormalizeBenchmarks
{
    #region Fields and Properties
    /// <summary>
    ///     Gets or sets the dimensions of the benchmark image.
    /// </summary>
    [ParamsSource(nameof(Sizes))]
    public (int Cols, int Rows) Size { get; set; }

    /// <summary>
    ///     Input bitmap used by the benchmark.
    /// </summary>
    private SKBitmap? _bitmap;
    /// <summary>
    ///     Pixel-space normalization means.
    /// </summary>
    private static readonly float[] MeanValues = [127.5F, 127.5F, 127.5F];
    /// <summary>
    ///     Inverse pixel-space normalization standard deviations.
    /// </summary>
    private static readonly float[] NormValues = [1.0F / 127.5F, 1.0F / 127.5F, 1.0F / 127.5F];
    #endregion

    #region Sizes
    /// <summary>
    ///     Returns representative recognizer and detector image dimensions.
    /// </summary>
    public static IEnumerable<(int Cols, int Rows)> Sizes() => [(320, 48), (3956, 736)];
    #endregion

    #region Setup
    /// <summary>
    ///     Creates deterministic image data and checks both implementations agree.
    /// </summary>
    [GlobalSetup]
    public void Setup()
    {
        var info = new SKImageInfo(Size.Cols, Size.Rows, SKColorType.Bgra8888, SKAlphaType.Opaque);
        var bitmap = new SKBitmap(info);

        var rng = new Random(42);
        var pixels = bitmap.GetPixelSpan();
        rng.NextBytes(pixels);

        _bitmap = bitmap;

        if (!ResultsMatch())
        {
            throw new InvalidOperationException("The two normalize arms disagree - benchmark would not be comparing like for like.");
        }
    }

    #endregion

    #region Cleanup
    /// <summary>
    ///     Disposes the benchmark bitmap.
    /// </summary>
    [GlobalCleanup]
    public void Cleanup() => _bitmap?.Dispose();
    #endregion

    #region TensorIndexer
    /// <summary>
    ///     Measures normalization using the tensor indexer.
    /// </summary>
    [Benchmark(Baseline = true, Description = "Tensor indexer (current)")]
    public float TensorIndexer()
    {
        var t = SubtractMeanNormalizeTensorIndexer(_bitmap!, MeanValues, NormValues);
        return t[0, 0, 0, 0];
    }

    #endregion

    #region BufferSpan
    /// <summary>
    ///     Measures normalization using the tensor buffer span.
    /// </summary>
    [Benchmark(Description = "Buffer span, linear index")]
    public float BufferSpan()
    {
        var t = SubtractMeanNormalizeBufferSpan(_bitmap!, MeanValues, NormValues);
        return t[0, 0, 0, 0];
    }

    #endregion

    #region ResultsMatch
    /// <summary>
    ///     Checks that both normalization implementations produce the same tensor values.
    /// </summary>
    private bool ResultsMatch()
    {
        var a = (DenseTensor<float>)SubtractMeanNormalizeTensorIndexer(_bitmap!, MeanValues, NormValues);
        var b = (DenseTensor<float>)SubtractMeanNormalizeBufferSpan(_bitmap!, MeanValues, NormValues);
        return a.Buffer.Span.SequenceEqual(b.Buffer.Span);
    }

    #endregion

    #region SubtractMeanNormalizeTensorIndexer
    /// <summary>
    ///     Line-for-line copy of the current <see cref="OcrUtils.SubtractMeanNormalize"/> body (Bgra8888 branch only).
    /// </summary>
    private static Tensor<float> SubtractMeanNormalizeTensorIndexer(SKBitmap src, float[] meanVals, float[] normVals)
    {
        const int index = 0;
        const int batchSize = 1;

        var cols = src.Width;
        var rows = src.Height;
        var channels = src.BytesPerPixel;
        var rowBytes = src.RowBytes;

        const int expChannels = 3;

        Tensor<float> inputTensor = new DenseTensor<float>([batchSize, expChannels, rows, cols]);

        ReadOnlySpan<byte> span = src.GetPixelSpan();

        for (var r = 0; r < rows; ++r)
        {
            var rowBase = r * rowBytes;
            for (var c = 0; c < cols; ++c)
            {
                var pixelBase = rowBase + c * channels;
                for (var ch = 0; ch < expChannels; ++ch)
                {
                    var value = span[pixelBase + ch];
                    inputTensor[index, ch, r, c] = (value - meanVals[ch]) * normVals[ch];
                }
            }
        }

        return inputTensor;
    }

    #endregion

    #region SubtractMeanNormalizeBufferSpan
    /// <summary>
    ///     Same math, writing straight to the DenseTensor's contiguous buffer with computed NCHW offsets.
    /// </summary>
    private static Tensor<float> SubtractMeanNormalizeBufferSpan(SKBitmap src, float[] meanVals, float[] normVals)
    {
        const int batchSize = 1;

        var cols = src.Width;
        var rows = src.Height;
        var channels = src.BytesPerPixel;
        var rowBytes = src.RowBytes;

        const int expChannels = 3;

        var inputTensor = new DenseTensor<float>([batchSize, expChannels, rows, cols]);
        var dst = inputTensor.Buffer.Span;
        var channelStride = rows * cols;

        ReadOnlySpan<byte> span = src.GetPixelSpan();

        for (var r = 0; r < rows; ++r)
        {
            var rowBase = r * rowBytes;
            var pixelRowBase = r * cols;
            for (var c = 0; c < cols; ++c)
            {
                var pixelBase = rowBase + c * channels;
                var p = pixelRowBase + c;
                for (var ch = 0; ch < expChannels; ++ch)
                {
                    var value = span[pixelBase + ch];
                    dst[ch * channelStride + p] = (value - meanVals[ch]) * normVals[ch];
                }
            }
        }

        return inputTensor;
    }
    #endregion
}
