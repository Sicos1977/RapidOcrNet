using Microsoft.ML.OnnxRuntime;

namespace RapidOcrNet.Benchmarks;

/// <summary>
/// The per-model options for one <see cref="ProviderLayout"/>, plus ownership of the
/// <see cref="SessionOptions"/> behind them. <see cref="RapidOcrSessionOptions"/> leaves
/// caller-supplied options to the caller, so this is what disposes them.
/// </summary>
internal sealed class PerModelSessionOptions : IDisposable
{
    #region Fields and Properties
    /// <summary>
    ///     Session options owned by this wrapper.
    /// </summary>
    private readonly SessionOptions[] _owned;

    /// <summary>
    ///     Gets the options supplied to the OCR pipeline.
    /// </summary>
    public RapidOcrSessionOptions Options { get; }
    #endregion

    #region Constructor
    /// <summary>
    ///     Wraps the per-model options and the resources to dispose.
    /// </summary>
    internal PerModelSessionOptions(RapidOcrSessionOptions options, SessionOptions[] owned)
    {
        Options = options;
        _owned = owned;
    }
    #endregion

    #region Dispose
    /// <summary>
    ///     Releases all session options owned by the wrapper.
    /// </summary>
    public void Dispose()
    {
        foreach (var options in _owned)
        {
            options.Dispose();
        }
    }
    #endregion
}