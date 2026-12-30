namespace RapidOcrNet.Benchmarks;

/// <summary>
///     Which ONNX Runtime execution provider a benchmark builds its sessions with.
/// </summary>
internal enum ExecutionProviderKind
{
    /// <summary>
    ///     Stock RapidOcrNet behaviour: the built-in CPU provider.
    /// </summary>
    Cpu,

    /// <summary>
    ///     CPU provider with the WebGPU plugin EP appended in front of it.
    /// </summary>
    WebGpu
}