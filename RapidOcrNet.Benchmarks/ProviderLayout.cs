namespace RapidOcrNet.Benchmarks;

/// <summary>
/// Which execution provider each of the three models runs on. The shape issue #51 asks for is
/// the provider on the two big graphs (detector, recognizer) and plain CPU for the tiny
/// classifier, whose dispatch overhead on an accelerator can outweigh its compute.
/// </summary>
/// <param name="Det">Provider for the detector.</param>
/// <param name="Cls">Provider for the classifier.</param>
/// <param name="Rec">Provider for the recognizer.</param>
internal readonly record struct ProviderLayout(
    ExecutionProviderKind Det,
    ExecutionProviderKind Cls,
    ExecutionProviderKind Rec)
{
    #region All
    /// <summary>
    ///     Creates a layout using the same provider for all models.
    /// </summary>
    public static ProviderLayout All(ExecutionProviderKind kind) => new(kind, kind, kind);
    #endregion

    #region Uses
    /// <summary>
    ///     Determines whether any model uses the specified provider.
    /// </summary>
    public bool Uses(ExecutionProviderKind kind) => Det == kind || Cls == kind || Rec == kind;
    #endregion

    #region ToString
    /// <summary>
    ///     Returns a description of the providers used by the models.
    /// </summary>
    public override string ToString() => $"det={Det} cls={Cls} rec={Rec}";
    #endregion
}