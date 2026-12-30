using SkiaSharp;

namespace RapidOcrNet.Tests;

/// <summary>
///     The awaitable surface added for issue #27. These pin that awaiting produces exactly what the
///     synchronous call produces, and that the token and progress callback survive the hop onto the
///     thread pool. What they deliberately do not pin is any throughput claim: OCR here is CPU-bound
///     end to end, so <c>DetectAsync</c> moves the work to a pool thread rather than freeing one.
/// </summary>
public class AsyncTest
{
    #region Fields and Properties
    /// <summary>
    ///     Lazily initialized OCR engine shared by the tests.
    /// </summary>
    private static readonly Lazy<RapidOcr> Engine = new(() =>
    {
        var ocr = new RapidOcr();
        ocr.InitModels();
        return ocr;
    });
    #endregion

    #region LoadImage
    /// <summary>
    ///     Loads a test image from the images directory.
    /// </summary>
    private static SKBitmap LoadImage(string name)
    {
        var path = Path.Combine("images", name);
        Assert.True(File.Exists(path));
        return SKBitmap.Decode(path);
    }
    #endregion

    #region DetectAsyncMatchesDetect
    /// <summary>
    ///     Verifies that asynchronous recognition returns the synchronous text blocks.
    /// </summary>
    [Fact]
    public async Task DetectAsyncMatchesDetect()
    {
        using var a = LoadImage("en_rec.jpg");
        using var b = LoadImage("en_rec.jpg");

        var sync = Engine.Value.Detect(a, RapidOcrOptions.Default);
        var async = await Engine.Value.DetectAsync(b, RapidOcrOptions.Default);

        Assert.Equal(sync.TextBlocks.Length, async.TextBlocks.Length);
        for (var i = 0; i < sync.TextBlocks.Length; i++) Assert.Equal(sync.TextBlocks[i].Text, async.TextBlocks[i].Text);
    }
    #endregion

    #region DetectAsyncFromPathMatchesDetectFromPath
    /// <summary>
    ///     Verifies that asynchronous path recognition returns the synchronous text.
    /// </summary>
    [Fact]
    public async Task DetectAsyncFromPathMatchesDetectFromPath()
    {
        var path = Path.Combine("images", "en_rec.jpg");

        var sync = Engine.Value.Detect(path, RapidOcrOptions.Default);
        var async = await Engine.Value.DetectAsync(path, RapidOcrOptions.Default);

        Assert.Equal(sync.StrRes, async.StrRes);
    }
    #endregion

    #region DetectBoxesAsyncMatchesDetectBoxes
    /// <summary>
    ///     Verifies that asynchronous box detection preserves the synchronous box coordinates.
    /// </summary>
    [Fact]
    public async Task DetectBoxesAsyncMatchesDetectBoxes()
    {
        using var a = LoadImage("en_rec.jpg");
        using var b = LoadImage("en_rec.jpg");

        var sync = Engine.Value.DetectBoxes(a, RapidOcrOptions.Default);
        var async = await Engine.Value.DetectBoxesAsync(b, RapidOcrOptions.Default);

        Assert.Equal(sync.Count, async.Count);
        for (var i = 0; i < sync.Count; i++) Assert.Equal(sync[i].BoxPoints, async[i].BoxPoints);
    }
    #endregion

    #region DetectBoxesAsyncFromPathMatchesDetectBoxesFromPath
    /// <summary>
    ///     Verifies that asynchronous path box detection returns the same number of boxes.
    /// </summary>
    [Fact]
    public async Task DetectBoxesAsyncFromPathMatchesDetectBoxesFromPath()
    {
        var path = Path.Combine("images", "en_rec.jpg");

        var sync = Engine.Value.DetectBoxes(path, RapidOcrOptions.Default);
        var async = await Engine.Value.DetectBoxesAsync(path, RapidOcrOptions.Default);

        Assert.Equal(sync.Count, async.Count);
    }
    #endregion

    #region DetectAsyncThrowsWhenAlreadyCancelled
    /// <summary>
    ///     Verifies that an already-cancelled token cancels asynchronous recognition.
    /// </summary>
    [Fact]
    public async Task DetectAsyncThrowsWhenAlreadyCancelled()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        using var originSrc = LoadImage("en_rec.jpg");

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => Engine.Value.DetectAsync(originSrc, RapidOcrOptions.Default, cancellationToken: cts.Token));
    }
    #endregion

    #region DetectBoxesAsyncThrowsWhenAlreadyCancelled
    /// <summary>
    ///     Verifies that an already-cancelled token cancels asynchronous box detection.
    /// </summary>
    [Fact]
    public async Task DetectBoxesAsyncThrowsWhenAlreadyCancelled()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        using var originSrc = LoadImage("en_rec.jpg");

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => Engine.Value.DetectBoxesAsync(originSrc, RapidOcrOptions.Default, cts.Token));
    }
    #endregion

    #region DetectAsyncFromMissingPathThrowsFileNotFound
    /// <summary>
    ///     Verifies that a missing image path faults the asynchronous operation.
    /// </summary>
    [Fact]
    public async Task DetectAsyncFromMissingPathThrowsFileNotFound()
    {
        // The path overload validates before any work is scheduled; awaiting must surface that
        // as a faulted task rather than swallowing it or throwing synchronously out of the call.
        await Assert.ThrowsAsync<FileNotFoundException>(
            () => Engine.Value.DetectAsync("images/does-not-exist.png", RapidOcrOptions.Default));
    }
    #endregion

    #region DetectAsyncReportsProgress
    /// <summary>
    ///     Verifies that asynchronous recognition reports progress for detected lines.
    /// </summary>
    [Fact]
    public async Task DetectAsyncReportsProgress()
    {
        var reports = new List<(int Completed, int Total)>();
        using var originSrc = LoadImage("en_rec.jpg");

        var result = await Engine.Value.DetectAsync(originSrc, RapidOcrOptions.Default,
            new SyncProgress<(int Completed, int Total)>(r => { lock (reports) { reports.Add(r); } }));

        Assert.NotEmpty(reports);
        Assert.Equal(reports[0].Total, reports.Count);
        Assert.True(reports[0].Total >= result.TextBlocks.Length);
    }
    #endregion

    /// <summary>
    ///     Invokes the handler inline, so reports are observed on the thread that produced them
    ///     rather than posted elsewhere and possibly missed. Same reasoning as in CancellationTest.
    /// </summary>
    /// <param name="handler">Handler invoked for each progress report.</param>
    private sealed class SyncProgress<T>(Action<T> handler) : IProgress<T>
    {
        #region Report
        /// <summary>
        ///     Invokes the progress handler on the reporting thread.
        /// </summary>
        public void Report(T value) => handler(value);
        #endregion
    }
}
