using SkiaSharp;

namespace RapidOcrNet;

/// <summary>
///     Describes recognized text and its word-level bounding box.
/// </summary>
public sealed class WordBox : ITextBox
{
    #region Properties
    /// <summary>
    ///     Gets the recognized text.
    /// </summary>
    public required string Text { get; init; }

    /// <summary>
    ///     Gets the vertices of the word bounding box.
    /// </summary>
    public required SKPointI[] BoxPoints { get; init; }

    /// <summary>
    ///     Gets the recognition confidence score.
    /// </summary>
    public required float Score { get; init; }
    #endregion

    #region ToString
    /// <summary>
    ///     Returns a textual description of the word box.
    /// </summary>
    public override string ToString()
    {
        return $"WordBox[Text({Text}),Score({Score}),[x: {BoxPoints[0].X}, y: {BoxPoints[0].Y}], [x: {BoxPoints[1].X}, y: {BoxPoints[1].Y}], [x: {BoxPoints[2].X}, y: {BoxPoints[2].Y}], [x: {BoxPoints[3].X}, y: {BoxPoints[3].Y}]]";
    }
    #endregion
}