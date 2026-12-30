namespace RapidOcrNet;

/// <summary>
///     Describes a text-line orientation prediction.
/// </summary>
public sealed class Angle
{
    #region Properties
    /// <summary>
    ///     Gets the predicted orientation index, or a negative value when disabled.
    /// </summary>
    public int Index { get; internal set; }

    /// <summary>
    ///     Gets the confidence of the orientation prediction.
    /// </summary>
    public float Score { get; internal init; }

    /// <summary>
    ///     Gets the orientation classification time in milliseconds.
    /// </summary>
    public float Time { get; internal set; }
    #endregion

    #region ToString
    /// <summary>
    ///     Returns a textual description of the prediction.
    /// </summary>
    public override string ToString()
    {
        var header = Index >= 0 ? "Angle" : "AngleDisabled";
        return $"{header}[Index({Index}), Score({Score}), Time({Time}ms)]";
    }
    #endregion
}