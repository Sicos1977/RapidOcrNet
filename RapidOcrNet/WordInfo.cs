namespace RapidOcrNet;

/// <summary>
///     Stores decoded words and their recognition metadata.
/// </summary>
internal sealed class WordInfo
{
    #region Properties
    /// <summary>
    ///     Gets the character sequences grouped by word.
    /// </summary>
    public List<List<string>> Words { get; } = [];

    /// <summary>
    ///     Gets the recognition columns grouped by word.
    /// </summary>
    public List<List<int>> WordCols { get; } = [];

    /// <summary>
    ///     Gets the type of each decoded word.
    /// </summary>
    public List<WordType> WordTypes { get; } = [];

    /// <summary>
    ///     Gets the character confidence scores.
    /// </summary>
    public List<float> Confs { get; } = [];

    /// <summary>
    ///     Effective total column count (CTC time dimension), used for column→pixel mapping.
    /// </summary>
    public float LineTxtLen { get; internal set; }
    #endregion
}