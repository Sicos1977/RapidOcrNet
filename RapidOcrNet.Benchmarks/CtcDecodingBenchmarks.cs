// Apache-2.0 license

using BenchmarkDotNet.Attributes;
using Microsoft.ML.OnnxRuntime.Tensors;

namespace RapidOcrNet.Benchmarks;

/// <summary>
/// Isolates the CTC-decoding loop in <see cref="TextRecognizer.ScoreToTextLine"/> (GitHub
/// issue #49): does replacing repeated <c>Tensor&lt;float&gt;[0, i, j]</c> indexing with a
/// one-time copy to a flat array plus linear indexing (<c>flat[i * w + j]</c>) pay off, and at
/// what dictionary size?
/// </summary>
/// <remarks>
/// <para>
/// <c>W</c> (character classes) spans the dictionaries this repo actually ships or that the
/// issue names: the PP-OCRv5 Latin dict (502 keys, <c>models/v5/ppocrv5_latin_dict.txt</c>),
/// the Tibetan model the issue describes (6625 keys), the PP-OCRv6 <i>tiny</i> dict (6904
/// keys, <c>models/v6/ppocrv6_tiny_dict.txt</c>) and the PP-OCRv6 <i>default</i> dict this
/// repo's own <see cref="OcrPipelineBenchmarks"/> loads (18708 keys,
/// <c>models/v6/ppocrv6_dict.txt</c>) - so the issue's "only matters for exotic
/// large-dictionary models" framing can be checked against the model this library ships and
/// benchmarks by default.
/// </para>
/// <para>
/// <c>T</c> (time steps, i.e. <c>h</c> in <see cref="TextRecognizer.ScoreToTextLine"/>) covers
/// short and long crops. PP-OCR's CRNN backbone fixes crop height at 48 and downsamples the
/// resized width by ~8x, so <c>T ~ width / 8</c>: 40 is a short word-length crop, 160 a long
/// line.
/// </para>
/// <para>
/// A third arm goes further than the issue: <c>result.AsTensor&lt;float&gt;()</c> already
/// returns a <see cref="DenseTensor{T}"/>, which stores its data as one contiguous, row-major
/// <see cref="DenseTensor{T}.Buffer"/> - the exact layout the issue's <c>ToArray()</c> copies
/// into a new array. Reading that buffer directly via <see cref="ScoreToTextLineBufferSpan"/>
/// gets the same linear-indexing win with none of the copy.
/// </para>
/// <para>
/// All three arms decode the same random scores into the same characters (verified once in
/// <see cref="ResultsMatch"/>), so <c>Ratio</c> here is a clean speed comparison, not a
/// correctness trade-off.
/// </para>
/// </remarks>
[MemoryDiagnoser]
public class CtcDecodingBenchmarks
{
    #region Fields and Properties
    /// <summary>
    ///     Gets or sets the number of character classes.
    /// </summary>
    [Params(502, 6625, 6904, 18708)]
    public int W { get; set; }

    /// <summary>
    ///     Gets or sets the number of recognition timesteps.
    /// </summary>
    [Params(40, 160)]
    public int T { get; set; }

    /// <summary>
    ///     Input scores used by the decoding benchmarks.
    /// </summary>
    private DenseTensor<float>? _tensor;
    /// <summary>
    ///     Character dictionary used by the decoding benchmarks.
    /// </summary>
    private string[] _keys = [];
    #endregion

    #region Setup
    /// <summary>
    ///     Creates deterministic input scores and checks that all decoders agree.
    /// </summary>
    [GlobalSetup]
    public void Setup()
    {
        var rng = new Random(42);
        var tensor = new DenseTensor<float>([1, T, W]);
        for (var i = 0; i < T; i++)
        {
            for (var j = 0; j < W; j++)
            {
                tensor[0, i, j] = (float)rng.NextDouble();
            }
        }
        _tensor = tensor;

        _keys = new string[W];
        for (var i = 0; i < W; i++)
        {
            _keys[i] = i.ToString();
        }

        if (!ResultsMatch())
        {
            throw new InvalidOperationException("The two decoding arms disagree - benchmark would not be comparing like for like.");
        }
    }

    #endregion

    #region TensorIndexer
    /// <summary>
    ///     Measures decoding via the tensor indexer.
    /// </summary>
    [Benchmark(Baseline = true, Description = "Tensor indexer (current)")]
    public int TensorIndexer() => ScoreToTextLineTensorIndexer(_tensor!, _keys).Length;
    #endregion

    #region LinearIndex
    /// <summary>
    ///     Measures decoding after copying scores to a flat array.
    /// </summary>
    [Benchmark(Description = "Flatten + linear index (issue #49)")]
    public int LinearIndex() => ScoreToTextLineLinearIndex(_tensor!, _keys).Length;
    #endregion

    #region BufferSpan
    /// <summary>
    ///     Measures decoding directly from the tensor buffer.
    /// </summary>
    [Benchmark(Description = "Buffer span, no copy (further improvement)")]
    public int BufferSpan() => ScoreToTextLineBufferSpan(_tensor!, _keys).Length;
    #endregion

    #region ResultsMatch
    /// <summary>
    ///     Checks that all decoding implementations produce the same characters.
    /// </summary>
    private bool ResultsMatch()
    {
        var a = ScoreToTextLineTensorIndexer(_tensor!, _keys);
        var b = ScoreToTextLineLinearIndex(_tensor!, _keys);
        var c = ScoreToTextLineBufferSpan(_tensor!, _keys);
        return a.SequenceEqual(b) && a.SequenceEqual(c);
    }

    #endregion

    #region ScoreToTextLineTensorIndexer
    /// <summary>
    ///     Line-for-line copy of the current <see cref="TextRecognizer.ScoreToTextLine"/> body.
    /// </summary>
    private static string[] ScoreToTextLineTensorIndexer(Tensor<float> srcData, string[] keys)
    {
        var dimensions = srcData.Dimensions;
        var h = dimensions[1];
        var w = dimensions[2];

        var lastIndex = 0;
        var chars = new List<string>();

        for (var i = 0; i < h; i++)
        {
            var maxIndex = 0;
            var maxValue = -1000F;

            for (var j = 0; j < w; j++)
            {
                var v = srcData[0, i, j];
                if (v > maxValue)
                {
                    maxIndex = j;
                    maxValue = v;
                }
            }

            if (maxIndex > 0 && maxIndex < keys.Length && !(i > 0 && maxIndex == lastIndex))
            {
                chars.Add(keys[maxIndex]);
            }

            lastIndex = maxIndex;
        }

        return [.. chars];
    }

    #endregion

    #region ScoreToTextLineLinearIndex
    /// <summary>
    ///     The issue's suggested replacement: flatten once, then index with <c>i * w + j</c>.
    /// </summary>
    private static string[] ScoreToTextLineLinearIndex(Tensor<float> srcData, string[] keys)
    {
        var dimensions = srcData.Dimensions;
        var h = dimensions[1];
        var w = dimensions[2];

        var flat = srcData.ToArray(); // the copy the issue proposes to pay once
        ReadOnlySpan<float> span = flat;

        var lastIndex = 0;
        var chars = new List<string>();

        for (var i = 0; i < h; i++)
        {
            var maxIndex = 0;
            var maxValue = float.NegativeInfinity;
            var offset = i * w;

            for (var j = 0; j < w; j++)
            {
                var v = span[offset + j];
                if (v > maxValue)
                {
                    maxIndex = j;
                    maxValue = v;
                }
            }

            if (maxIndex > 0 && maxIndex < keys.Length && !(i > 0 && maxIndex == lastIndex))
            {
                chars.Add(keys[maxIndex]);
            }

            lastIndex = maxIndex;
        }

        return [.. chars];
    }

    #endregion

    #region ScoreToTextLineBufferSpan
    /// <summary>
    /// Skips the copy entirely: <paramref name="srcData"/> is already a
    /// <see cref="DenseTensor{T}"/>, whose backing <see cref="DenseTensor{T}.Buffer"/> is
    /// already the contiguous, row-major layout the issue's <c>ToArray()</c> would recreate.
    /// </summary>
    private static string[] ScoreToTextLineBufferSpan(DenseTensor<float> srcData, string[] keys)
    {
        var dimensions = srcData.Dimensions;
        var h = dimensions[1];
        var w = dimensions[2];

        ReadOnlySpan<float> span = srcData.Buffer.Span;

        var lastIndex = 0;
        var chars = new List<string>();

        for (var i = 0; i < h; i++)
        {
            var maxIndex = 0;
            var maxValue = float.NegativeInfinity;
            var offset = i * w;

            for (var j = 0; j < w; j++)
            {
                var v = span[offset + j];
                if (v > maxValue)
                {
                    maxIndex = j;
                    maxValue = v;
                }
            }

            if (maxIndex > 0 && maxIndex < keys.Length && !(i > 0 && maxIndex == lastIndex))
            {
                chars.Add(keys[maxIndex]);
            }

            lastIndex = maxIndex;
        }

        return [.. chars];
    }
    #endregion
}
