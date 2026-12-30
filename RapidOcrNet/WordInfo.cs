namespace RapidOcrNet;

internal sealed class WordInfo
{
    public List<List<string>> Words { get; } = [];

    public List<List<int>> WordCols { get; } = [];

    public List<WordType> WordTypes { get; } = [];

    public List<float> Confs { get; } = [];

    /// <summary>
    ///     Effective total column count (CTC time dimension), used for column→pixel mapping.
    /// </summary>
    public float LineTxtLen { get; internal set; }
}