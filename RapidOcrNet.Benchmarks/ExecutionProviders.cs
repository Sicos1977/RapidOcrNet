// Apache-2.0 license

using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.EP.WebGpu;

namespace RapidOcrNet.Benchmarks;

/// <summary>
/// Builds the <see cref="SessionOptions"/> the benchmarks hand to
/// <see cref="RapidOcr.InitModels(RapidOcrModelSet, SessionOptions)"/>, or, per model, to
/// <see cref="RapidOcr.InitModels(RapidOcrModelSet, RapidOcrSessionOptions)"/>.
/// </summary>
/// <remarks>
/// Both variants start from <see cref="RapidOcr.GetDefaultSessionOptions"/>, so graph
/// optimization level and thread counts are identical and the execution provider is the
/// only difference between the two arms of the comparison.
/// </remarks>
internal static class ExecutionProviders
{
    #region Fields and Properties
    /// <summary>
    ///     Name used to register the WebGPU execution provider library.
    /// </summary>
    private const string WebGpuLibraryRegistrationName = "webgpu_ep";

    /// <summary>
    /// Case-insensitive substring matched against the adapter description to pick which GPU
    /// the WebGPU EP runs on, e.g. <c>set RAPIDOCR_BENCH_WEBGPU_ADAPTER=NVIDIA</c>. Unset,
    /// ONNX Runtime's own first choice is used - which on a switchable-graphics laptop is
    /// commonly the integrated GPU, so the variable is the difference between measuring the
    /// iGPU and the discrete card.
    /// </summary>
    public const string AdapterEnvironmentVariable = "RAPIDOCR_BENCH_WEBGPU_ADAPTER";

    /// <summary>
    ///     Lazily registered and selected WebGPU device.
    /// </summary>
    private static readonly Lazy<OrtEpDevice> SWebGpuDevice = new(RegisterAndFindWebGpuDevice);
    #endregion

    #region IsWebGpuAvailable
    /// <summary>
    /// True when the WebGPU plugin EP loaded and reported a usable adapter. Checked before
    /// running the WebGPU arm so an unsupported machine fails with an explanation instead
    /// of silently benchmarking the CPU provider twice.
    /// </summary>
    public static bool IsWebGpuAvailable(out string? error)
    {
        try
        {
            _ = SWebGpuDevice.Value;
            error = null;
            return true;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            return false;
        }
    }

    #endregion

    #region WebGpuDevices
    /// <summary>
    /// Every adapter the WebGPU plugin EP offers, in the order ONNX Runtime returns them.
    /// </summary>
    public static IReadOnlyList<OrtEpDevice> WebGpuDevices()
    {
        _ = SWebGpuDevice.Value; // forces the one-time library registration
        return WebGpuDevices(OrtEnv.Instance(), WebGpuEp.GetEpName());
    }

    #endregion

    #region Describe
    /// <summary>
    ///     Describes one adapter in a single line.
    /// </summary>
    public static string Describe(OrtEpDevice device)
    {
        var hardware = device.HardwareDevice;

        var name = hardware.Metadata.Entries.TryGetValue("Description", out var description)
            ? description
            : $"vendor 0x{hardware.VendorId:X4} device 0x{hardware.DeviceId:X4}";

        return $"{hardware.Type} '{name}' ({hardware.Vendor})";
    }

    #endregion

    #region DescribeWebGpuDevice
    /// <summary>
    /// Describes the adapter the plugin EP selected. Worth printing with any result: on a
    /// laptop with switchable graphics the EP may well have picked the integrated GPU, and
    /// a number measured there says nothing about the discrete one.
    /// </summary>
    public static string DescribeWebGpuDevice() => Describe(SWebGpuDevice.Value);

    #endregion

    #region Create
    /// <summary>
    /// Creates session options for <paramref name="kind"/>. The caller owns the returned
    /// instance and must dispose it once the sessions have been created - ONNX Runtime
    /// copies the settings into each session, so the options object is not needed
    /// afterwards.
    /// </summary>
    /// <param name="kind">Which execution provider to configure.</param>
    /// <param name="numThread">
    /// Intra/inter-op thread count passed through to <see cref="RapidOcr.GetDefaultSessionOptions"/>.
    /// 0 leaves ONNX Runtime's default (one thread per logical core).
    /// </param>
    public static SessionOptions Create(ExecutionProviderKind kind, int numThread = 0)
    {
        var options = RapidOcr.GetDefaultSessionOptions(numThread);

        /* From NuGet package
        // Note: Error handling is omitted for brevity, except for the device-discovery check below.

        using Microsoft.ML.OnnxRuntime;
        using Microsoft.ML.OnnxRuntime.EP.WebGpu;

        // Register the WebGPU EP plugin library
        var env = OrtEnv.Instance();
        env.RegisterExecutionProviderLibrary("webgpu_ep", WebGpuEp.GetLibraryPath());

        // Find the WebGPU EP device
        OrtEpDevice? webGpuDevice = null;
        foreach (var d in env.GetEpDevices())
        {
            if (d.EpName == WebGpuEp.GetEpName())
            {
                webGpuDevice = d;
                break;
            }
        }
        if (webGpuDevice is null)
        {
            throw new InvalidOperationException("No WebGPU device found.");
        }

        // Create a session with the WebGPU EP
        using var sessionOptions = new SessionOptions();
        sessionOptions.AppendExecutionProvider(env, new[] { webGpuDevice }, new Dictionary<string, string>());

        using var session = new InferenceSession("model.onnx", sessionOptions);
         */

        if (kind == ExecutionProviderKind.WebGpu)
        {
            try
            {
                // Appending leaves the CPU provider registered behind WebGPU, so any node
                // the plugin cannot handle still runs - which is exactly the configuration
                // a consumer would ship, and why the win can be partial.
                options.AppendExecutionProvider(
                    OrtEnv.Instance(),
                    [SWebGpuDevice.Value],
                    new Dictionary<string, string>());
            }
            catch
            {
                options.Dispose();
                throw;
            }
        }

        return options;
    }

    #endregion

    #region CreatePerModel
    /// <summary>
    /// Creates per-model session options for <paramref name="layout"/>. Every slot is filled
    /// explicitly, each from <see cref="Create"/>, so graph optimization and thread counts
    /// match the single-provider arms and the layout is the only variable. Models on the same
    /// provider share one <see cref="SessionOptions"/>. Dispose the result once the sessions
    /// have been created.
    /// </summary>
    public static PerModelSessionOptions CreatePerModel(ProviderLayout layout, int numThread = 0)
    {
        var byKind = new Dictionary<ExecutionProviderKind, SessionOptions>();
        try
        {
            SessionOptions For(ExecutionProviderKind kind)
            {
                if (!byKind.TryGetValue(kind, out var options))
                {
                    options = Create(kind, numThread);
                    byKind.Add(kind, options);
                }

                return options;
            }

            var sessionOptions = new RapidOcrSessionOptions
            {
                Det = For(layout.Det),
                Cls = For(layout.Cls),
                Rec = For(layout.Rec)
            };

            return new PerModelSessionOptions(sessionOptions, [.. byKind.Values]);
        }
        catch
        {
            foreach (var options in byKind.Values)
            {
                options.Dispose();
            }

            throw;
        }
    }

    #endregion

    #region RegisterAndFindWebGpuDevice
    /// <summary>
    ///     Registers the WebGPU plugin and selects a matching device.
    /// </summary>
    private static OrtEpDevice RegisterAndFindWebGpuDevice()
    {
        var env = OrtEnv.Instance();

        // Registration is per-process and throws if the same name is registered twice;
        // Lazy<T> guarantees this runs once. Each benchmark case gets a fresh process,
        // so there is no state carried between cases either.
        env.RegisterExecutionProviderLibrary(WebGpuLibraryRegistrationName, WebGpuEp.GetLibraryPath());

        var epName = WebGpuEp.GetEpName();
        var wanted = Environment.GetEnvironmentVariable(AdapterEnvironmentVariable);

        OrtEpDevice? first = null;
        foreach (var device in env.GetEpDevices())
        {
            if (device.EpName != epName)
            {
                continue;
            }

            first ??= device;

            if (string.IsNullOrEmpty(wanted) || Describe(device).Contains(wanted, StringComparison.OrdinalIgnoreCase))
            {
                return device;
            }
        }

        if (first is not null)
        {
            // Silently falling back to a different GPU would attribute one adapter's numbers
            // to another, which is the whole point of the variable.
            throw new InvalidOperationException(
                $"No WebGPU adapter matched {AdapterEnvironmentVariable}='{wanted}'. Available: " +
                string.Join("; ", WebGpuDevices(env, epName).Select(Describe)));
        }

        throw new InvalidOperationException(
            $"The WebGPU plugin EP registered but exposed no '{epName}' device. On Windows this usually " +
            "means an outdated GPU driver; on Linux, a missing Vulkan loader (libvulkan.so.1).");
    }

    #endregion

    #region WebGpuDevices
    /// <summary>
    ///     Finds the devices exposed by a named execution provider.
    /// </summary>
    private static List<OrtEpDevice> WebGpuDevices(OrtEnv env, string epName)
    {
        var devices = new List<OrtEpDevice>();
        foreach (var device in env.GetEpDevices())
        {
            if (device.EpName == epName)
            {
                devices.Add(device);
            }
        }

        return devices;
    }
    #endregion
}
