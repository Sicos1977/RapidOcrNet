namespace RapidOcrNet;

/// <summary>
///     Exposes text together with its bounding box.
/// </summary>
public interface ITextBox : IBoxPoints
{
    #region Properties
    /// <summary>
    ///     Gets the text inside the bounding box.
    /// </summary>
    string Text { get; }
    #endregion
}