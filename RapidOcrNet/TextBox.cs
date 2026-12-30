using SkiaSharp;

namespace RapidOcrNet;

/// <summary>
///     Describes a detected text region.
/// </summary>
public sealed class TextBox : IBoxPoints
{
    #region Properties
    /// <summary>
    ///     Gets the vertices of the detected region.
    /// </summary>
    public required SKPointI[] BoxPoints { get; init; }

    /// <summary>
    ///     Gets the detection confidence score.
    /// </summary>
    public float Score { get; init; }
    #endregion

    #region ToString
    /// <summary>
    ///     Returns a textual description of the detected region.
    /// </summary>
    public override string ToString()
    {
        return $"TextBox[score({Score}),[x: {BoxPoints[0].X}, y: {BoxPoints[0].Y}], [x: {BoxPoints[1].X}, y: {BoxPoints[1].Y}], [x: {BoxPoints[2].X}, y: {BoxPoints[2].Y}], [x: {BoxPoints[3].X}, y: {BoxPoints[3].Y}]]";
    }
    #endregion
}