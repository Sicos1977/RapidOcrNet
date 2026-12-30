namespace RapidOcrNet;

public sealed class Angle
{
    public int Index { get; internal set; }
    public float Score { get; internal init; }
    public float Time { get; internal set; }

    public override string ToString()
    {
        var header = Index >= 0 ? "Angle" : "AngleDisabled";
        return $"{header}[Index({Index}), Score({Score}), Time({Time}ms)]";
    }
}