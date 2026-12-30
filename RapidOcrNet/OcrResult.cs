using System.Text;

namespace RapidOcrNet;

public sealed class OcrResult
{
    public required TextBlock[] TextBlocks { get; init; }
    public float DbNetTime { get; init; }
    public float DetectTime { get; init; }
    public required string StrRes { get; init; }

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
}
