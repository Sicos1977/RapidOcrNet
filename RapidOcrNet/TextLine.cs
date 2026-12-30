namespace RapidOcrNet;

/// <summary>
///     Contains the recognized characters and timing for a text line.
/// </summary>
public sealed class TextLine
{
    #region Properties
    /// <summary>
    ///     Gets the recognized characters.
    /// </summary>
    public string[]? Chars { get; init; }

    /// <summary>
    ///     Gets the confidence scores for the recognized characters.
    /// </summary>
    public float[]? CharScores { get; init; }

    /// <summary>
    ///     Gets the recognition column for each character.
    /// </summary>
    public int[]? CharCols { get; init; }

    /// <summary>
    ///     Raw CTC time dimension (number of timesteps the recognizer emitted).
    /// </summary>
    public int ColCount { get; init; }

    /// <summary>
    ///     Effective time-column count for the actual (non-padded) portion of this crop,
    ///     computed as <c>ColCount * wh_ratio / max_wh_ratio</c>. Used by <see cref="CalRecBoxes" />
    ///     to map CTC column indices to pixel positions when batched with right-padding.
    ///     Defaults to <see cref="ColCount" />.
    /// </summary>
    public float LineTxtLen { get; internal set; }

    /// <summary>
    ///     Wall-clock milliseconds spent recognizing this crop.
    /// </summary>
    /// <remarks>
    ///     Wall clock, not work done: with
    ///     <see cref="RapidOcrOptions.RecMaxDegreeOfParallelism" /> above 1 this includes whatever
    ///     the crop spent sharing the intra-op thread pool with the others in flight, so it grows
    ///     roughly with the degree of parallelism even as the page as a whole gets faster. Summing
    ///     it across crops therefore overstates the page; only <see cref="OcrResult.DetectTime" />
    ///     stays comparable between the serial and parallel paths.
    /// </remarks>
    public float Time { get; internal set; }
    #endregion

    #region ToString
    /// <summary>
    ///     Returns a textual description of the recognized line.
    /// </summary>
    public override string ToString()
    {
        if (Chars is null || CharScores is null) return "TextLine[No Data]";

        return $"TextLine[Text({string.Concat(Chars)}),CharScores({string.Join(",", CharScores)}),Time({Time}ms)]";
    }
    #endregion
}