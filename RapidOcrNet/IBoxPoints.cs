using SkiaSharp;

namespace RapidOcrNet;

/// <summary>
///     Exposes the vertices of a bounding box.
/// </summary>
public interface IBoxPoints
{
    #region Properties
    /// <summary>
    ///     Gets the vertices of the bounding box.
    /// </summary>
    SKPointI[] BoxPoints { get; }
    #endregion
}