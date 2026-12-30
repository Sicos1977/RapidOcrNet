using Microsoft.ML.OnnxRuntime;
using SkiaSharp;

namespace RapidOcrNet.Tests;

/// <summary>
///     Covers <see cref="RapidOcrSessionOptions" /> — loading the detector, classifier and recognizer
///     each with its own <see cref="SessionOptions" /> (issue #51).
/// </summary>
/// <remarks>
///     The tests run on CPU, so they cannot show a provider actually being picked per model. What
///     they pin is the part that can go wrong on any machine: a pipeline built from mixed explicit and
///     defaulted slots reads the same as the single-options one, and ownership is right — the caller's
///     options survive <c>InitModels</c>, and the defaults we build for null slots are not leaked into
///     the caller's hands.
/// </remarks>
public class SessionOptionsTest
{
    #region Fields and Properties
    /// <summary>
    ///     Lazily initialized reference pipeline using the default session options.
    /// </summary>
    private static readonly Lazy<RapidOcr> Reference = new(() =>
    {
        var ocr = new RapidOcr();
        ocr.InitModels();
        return ocr;
    });
    #endregion

    #region MixedSlotsMatchSingleOptions
    /// <summary>
    ///     Verifies that mixed model-specific session options produce the reference text.
    /// </summary>
    [Fact]
    public void MixedSlotsMatchSingleOptions()
    {
        using var cls = new SessionOptions();
        using var rec = RapidOcr.GetDefaultSessionOptions();

        // Det left null on purpose, so one model goes through the defaulting path.
        using var ocr = new RapidOcr();
        ocr.InitModels(RapidOcrModelSet.PpocRv5Latin, new RapidOcrSessionOptions { Cls = cls, Rec = rec });

        using var originSrc = SKBitmap.Decode(Path.Combine("images", "en_rec.jpg"));

        var options = RapidOcrOptions.Default with { DoAngle = true };
        var expected = Reference.Value.Detect(originSrc, options);
        var actual = ocr.Detect(originSrc, options);

        Assert.NotEmpty(expected.TextBlocks);
        Assert.Equal(expected.StrRes, actual.StrRes);
    }
    #endregion

    #region CallerOptionsAreNotDisposed
    /// <summary>
    ///     Verifies that caller-owned options remain usable after the pipeline is disposed.
    /// </summary>
    [Fact]
    public void CallerOptionsAreNotDisposed()
    {
        using var shared = RapidOcr.GetDefaultSessionOptions();

        using (var ocr = new RapidOcr())
        {
            ocr.InitModels(new RapidOcrSessionOptions { Det = shared, Cls = shared, Rec = shared });
        }

        // Still ours after the load and after the engine is gone; a second load proves it is
        // usable, not merely unclosed.
        Assert.False(shared.IsClosed);

        using var again = new RapidOcr();
        again.InitModels(RapidOcrModelSet.PpocRv5Latin, shared);
    }
    #endregion

    #region AllSlotsNullUsesDefaults
    /// <summary>
    ///     Verifies that null model-specific options use the defaults.
    /// </summary>
    [Fact]
    public void AllSlotsNullUsesDefaults()
    {
        using var ocr = new RapidOcr();
        ocr.InitModels(new RapidOcrSessionOptions { NumThread = 1 });

        using var originSrc = SKBitmap.Decode(Path.Combine("images", "en_rec.jpg"));

        var expected = Reference.Value.Detect(originSrc, RapidOcrOptions.Default);
        var actual = ocr.Detect(originSrc, RapidOcrOptions.Default);

        Assert.Equal(expected.StrRes, actual.StrRes);
    }
    #endregion

    #region NullArgumentsThrow
    /// <summary>
    ///     Verifies that explicitly null session options are rejected.
    /// </summary>
    [Fact]
    public void NullArgumentsThrow()
    {
        using var ocr = new RapidOcr();

        Assert.Throws<ArgumentNullException>(() => ocr.InitModels((RapidOcrSessionOptions)null!));
        Assert.Throws<ArgumentNullException>(() =>
            ocr.InitModels(RapidOcrModelSet.PpocRv5Latin, (RapidOcrSessionOptions)null!));

        // The single-options overloads never meant "defaults" for null; routing them through the
        // per-model path must not quietly change that.
        Assert.Throws<ArgumentNullException>(() => ocr.InitModels((SessionOptions)null!));
        Assert.Throws<ArgumentNullException>(() =>
            ocr.InitModels(RapidOcrModelSet.PpocRv5Latin, (SessionOptions)null!));
    }
    #endregion
}
