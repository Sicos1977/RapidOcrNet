using System.Text;
using SkiaSharp;

namespace RapidOcrNet;

public sealed class TextBlock : ITextBox
{
    public required string Text { get; init; }
    public required SKPointI[] BoxPoints { get; init; }
    public float BoxScore { get; init; }
    public int AngleIndex { get; init; }
    public float AngleScore { get; init; }
    public float AngleTime { get; init; }
    public required string[]? Chars { get; init; }
    public required float[]? CharScores { get; init; }
    public WordBox[]? WordResults { get; init; }

    /// <summary>
    ///     Wall-clock milliseconds spent recognizing this block's text line. Inflated by
    ///     concurrency — see <see cref="TextLine.Time" />, which it is taken from.
    /// </summary>
    public float CrnnTime { get; init; }

    /// <summary>
    ///     <see cref="AngleTime" /> plus <see cref="CrnnTime" />, so it carries the same caveat:
    ///     under <see cref="RapidOcrOptions.RecMaxDegreeOfParallelism" /> above 1 these are
    ///     overlapping wall-clock spans, and adding them up across blocks does not give the time
    ///     the page took.
    /// </summary>
    public float BlockTime { get; init; }

    public override string ToString()
    {
        var sb = new StringBuilder();
        sb.AppendLine("├─TextBlock");
        var textBox =
            $"│   ├──TextBox[score({BoxScore}),[x: {BoxPoints[0].X}, y: {BoxPoints[0].Y}], [x: {BoxPoints[1].X}, y: {BoxPoints[1].Y}], [x: {BoxPoints[2].X}, y: {BoxPoints[2].Y}], [x: {BoxPoints[3].X}, y: {BoxPoints[3].Y}]]";
        sb.AppendLine(textBox);
        var header = AngleIndex >= 0 ? "Angle" : "AngleDisabled";
        var angle = $"│   ├──{header}[Index({AngleIndex}), Score({AngleScore}), Time({AngleTime}ms)]";
        sb.AppendLine(angle);

        var textLine = $"│   ├──TextLine[Text({Text}),CharScores({string.Join(",", CharScores ?? [])}),Time({CrnnTime}ms)]";
        sb.AppendLine(textLine);
        sb.AppendLine($"│   └──BlockTime({BlockTime}ms)");
        return sb.ToString();
    }
}