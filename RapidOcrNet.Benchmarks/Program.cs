// Apache-2.0 license

using BenchmarkDotNet.Running;
using Microsoft.ML.OnnxRuntime;
using RapidOcrNet;
using RapidOcrNet.Benchmarks;
using SkiaSharp;

// "verify" is a cheap pre-flight: it proves the WebGPU EP actually loads, shows which
// adapter was picked, and checks the two providers agree on the text before anyone spends
// ten minutes measuring them. Everything else goes to BenchmarkDotNet.
if (args.Length > 0 && args[0].Equals("verify", StringComparison.OrdinalIgnoreCase))
{
    return Verify();
}

BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(args);
return 0;

#region Verify
// Check provider availability and recognition agreement before running benchmarks.
static int Verify()
{
    BenchmarkAssets.EnsureAvailable();
    Console.WriteLine($"Repository root : {BenchmarkAssets.RepoRoot}");
    Console.WriteLine("Model set       : PP-OCRv6 small");

    if (!ExecutionProviders.IsWebGpuAvailable(out var error))
    {
        Console.Error.WriteLine($"WebGPU EP unavailable: {error}");
        Console.Error.WriteLine("The CPU arm can still be measured (--filter \"*.Cpu*\"), but the comparison cannot.");
        return 1;
    }

    var selected = ExecutionProviders.DescribeWebGpuDevice();
    Console.WriteLine("WebGPU adapters : (* = in use)");
    foreach (var candidate in ExecutionProviders.WebGpuDevices())
    {
        var description = ExecutionProviders.Describe(candidate);
        Console.WriteLine($"  {(description == selected ? '*' : ' ')} {description}");
    }

    Console.WriteLine($"  select with {ExecutionProviders.AdapterEnvironmentVariable}=<substring>");
    Console.WriteLine();

    using var cpu = CreateOcr(ExecutionProviderKind.Cpu);
    using var webGpu = CreateOcr(ExecutionProviderKind.WebGpu);

    // The per-model layout from issue #51: accelerator on the two big graphs, CPU for the
    // classifier. Checked here too, since mixing providers is a new way to get different text.
    using var mixed = CreateMixedOcr(new ProviderLayout(
        ExecutionProviderKind.WebGpu, ExecutionProviderKind.Cpu, ExecutionProviderKind.WebGpu));

    var options = RapidOcrOptions.PpocRv6;
    var mismatches = 0;

    foreach (var image in BenchmarkAssets.Images.Keys)
    {
        using var bitmap = BenchmarkAssets.LoadImage(image);

        // One untimed pass each: the first inference on a session pays lazy allocation and,
        // on WebGPU, shader compilation. The reported numbers come from the second pass.
        _ = cpu.Detect(bitmap, options);
        _ = webGpu.Detect(bitmap, options);
        _ = mixed.Detect(bitmap, options);

        var cpuResult = cpu.Detect(bitmap, options);
        var webGpuResult = webGpu.Detect(bitmap, options);
        var mixedResult = mixed.Detect(bitmap, options);

        Console.WriteLine($"{image}  ({bitmap.Width}x{bitmap.Height})");
        Report("  CPU   ", cpuResult);
        Report("  WebGPU", webGpuResult);
        Report("  Mixed ", mixedResult);

        var same = string.Equals(cpuResult.StrRes, webGpuResult.StrRes, StringComparison.Ordinal)
                   && string.Equals(cpuResult.StrRes, mixedResult.StrRes, StringComparison.Ordinal);
        Console.WriteLine($"  text  : {(same ? "identical" : "DIFFERENT - a speed-up here would not be free")}");
        Console.WriteLine();

        if (!same)
        {
            mismatches++;
        }
    }

    if (mismatches > 0)
    {
        Console.Error.WriteLine($"{mismatches} image(s) produced different text between the providers.");
        return 2;
    }

    return 0;
}
#endregion

#region Report
// Print the elapsed time for each OCR stage.
static void Report(string label, OcrResult result)
{
    var crnn = 0f;
    var angle = 0f;
    foreach (var block in result.TextBlocks)
    {
        crnn += block.CrnnTime;
        angle += block.AngleTime;
    }

    Console.WriteLine($"{label}: total {result.DetectTime,8:F1} ms | detector {result.DbNetTime,7:F1} ms | " +
                      $"cls {angle,7:F1} ms | rec {crnn,8:F1} ms | {result.TextBlocks.Length} blocks");
}
#endregion

#region CreateOcr
// Initialize all OCR stages with the same execution provider.
static RapidOcr CreateOcr(ExecutionProviderKind kind)
{
    var ocr = new RapidOcr();
    using var sessionOptions = ExecutionProviders.Create(kind);
    ocr.InitModels(BenchmarkAssets.PpocRv6Small, sessionOptions);
    return ocr;
}
#endregion

#region CreateMixedOcr
// Initialize each OCR stage with the provider selected in the layout.
static RapidOcr CreateMixedOcr(ProviderLayout layout)
{
    var ocr = new RapidOcr();
    using var sessionOptions = ExecutionProviders.CreatePerModel(layout);
    ocr.InitModels(BenchmarkAssets.PpocRv6Small, sessionOptions.Options);
    return ocr;
}
#endregion
