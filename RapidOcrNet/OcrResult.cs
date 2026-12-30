using System.Text;

namespace RapidOcrNet;

/// <summary>
///     Contains the text blocks and timings produced by an OCR operation.
/// </summary>
public sealed class OcrResult
{
    #region Properties
    /// <summary>
    ///     Gets the detected and recognized text blocks.
    /// </summary>
    public required TextBlock[] TextBlocks { get; init; }

    /// <summary>
    ///     Gets the text detection time in milliseconds.
    /// </summary>
    public float DbNetTime { get; init; }

    /// <summary>
    ///     Gets the overall OCR operation time in milliseconds.
    /// </summary>
    public float DetectTime { get; init; }

    /// <summary>
    ///     Gets the combined recognized text.
    /// </summary>
    public required string StrRes { get; init; }
    #endregion

    #region ToString
    /// <summary>
    ///     Returns a textual description of the OCR result.
    /// </summary>
    public override string ToString()
    {
        var sb = new StringBuilder();
        sb.AppendLine("OcrResult");
        foreach (var x in TextBlocks) sb.Append(x);

        sb.AppendLine($"├─DbNetTime({DbNetTime}ms)");
        sb.AppendLine($"├─DetectTime({DetectTime}ms)");
        sb.AppendLine($"└─StrRes({StrRes})");
        return sb.ToString();
    }
    #endregion
}
