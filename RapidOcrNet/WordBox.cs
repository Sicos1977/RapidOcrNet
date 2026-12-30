using SkiaSharp;

namespace RapidOcrNet;

public sealed class WordBox : ITextBox
{
    public required string Text { get; init; }

    public required SKPointI[] BoxPoints { get; init; }

    public required float Score { get; init; }

    public override string ToString()
    {
        return $"WordBox[Text({Text}),Score({Score}),[x: {BoxPoints[0].X}, y: {BoxPoints[0].Y}], [x: {BoxPoints[1].X}, y: {BoxPoints[1].Y}], [x: {BoxPoints[2].X}, y: {BoxPoints[2].Y}], [x: {BoxPoints[3].X}, y: {BoxPoints[3].Y}]]";
    }
}