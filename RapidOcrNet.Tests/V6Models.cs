namespace RapidOcrNet.Tests;

/// <summary>
///     Whether a PP-OCRv6 model set is present. Only the tiny and small sets are committed; the
///     medium detector and recognizer are around 176MB together and are left out of the repository
///     and the NuGet alike, so a clean checkout genuinely cannot run the medium tests. Absent models
///     are a missing prerequisite rather than a defect, so the tests that need them report as skipped.
/// </summary>
internal static class V6Models
{
    #region For
    /// <summary>
    ///     Selects the model set corresponding to the requested size.
    /// </summary>
    public static RapidOcrModelSet For(V6Size size) => size switch
    {
        V6Size.Tiny => RapidOcrModelSet.PpocRv6Tiny,
        V6Size.Small => RapidOcrModelSet.PpocRv6Small,
        V6Size.Medium => RapidOcrModelSet.PpocRv6Medium,
        _ => throw new ArgumentOutOfRangeException(nameof(size), size, "Unknown PP-OCRv6 model size.")
    };
    #endregion

    #region SkipReason
    /// <summary>
    ///     Null when every file the set needs is present, otherwise the reason to skip. Model paths
    ///     are relative to the output directory, and this runs at discovery time where the current
    ///     directory is not guaranteed to be that, so the assembly's own location is tried as well.
    /// </summary>
    public static string? SkipReason(V6Size size)
    {
        var models = For(size);

        foreach (var path in new[] { models.DetModelPath, models.ClsModelPath, models.RecModelPath, models.KeysPath })
            if (!File.Exists(path) && !File.Exists(Path.Combine(AppContext.BaseDirectory, path)))
                return $"PP-OCRv6 {size} models are not available: '{path}' is missing. " +
                       "Supply the file to run this test.";

        return null;
    }
    #endregion
}