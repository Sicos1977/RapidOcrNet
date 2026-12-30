using Microsoft.ML.OnnxRuntime;

namespace RapidOcrNet.Benchmarks;

/// <summary>
/// The per-model options for one <see cref="ProviderLayout"/>, plus ownership of the
/// <see cref="SessionOptions"/> behind them. <see cref="RapidOcrSessionOptions"/> leaves
/// caller-supplied options to the caller, so this is what disposes them.
/// </summary>
internal sealed class PerModelSessionOptions : IDisposable
{
    private readonly SessionOptions[] _owned;

    public RapidOcrSessionOptions Options { get; }

    internal PerModelSessionOptions(RapidOcrSessionOptions options, SessionOptions[] owned)
    {
        Options = options;
        _owned = owned;
    }

    public void Dispose()
    {
        foreach (var options in _owned)
        {
            options.Dispose();
        }
    }
}