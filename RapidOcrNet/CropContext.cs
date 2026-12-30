using SkiaSharp;

namespace RapidOcrNet;

/// <summary>
///     Geometry bookkeeping recorded while cropping a detection quad out of the source image.
///     Used to map word-box rectangles in recognized-image coords back to original source coords.
/// </summary>
internal readonly struct CropContext
{
    public readonly int Left;
    public readonly int Top;

    /// <summary>Width of the rectified strip (partImg) before any 90° pre-rotation.</summary>
    public readonly int PartImgWidth;

    /// <summary>Height of the rectified strip (partImg) before any 90° pre-rotation.</summary>
    public readonly int PartImgHeight;

    /// <summary>Forward perspective matrix mapping imgCrop coords → partImg coords.</summary>
    public readonly SKMatrix PerspectiveMatrix;

    public readonly bool HasPerspective;

    /// <summary>True if a 90° CW rotation was applied to partImg before recognition.</summary>
    public readonly bool Rotated90;

    public CropContext(int left, int top, int partImgWidth, int partImgHeight,
        SKMatrix perspectiveMatrix, bool hasPerspective, bool rotated90)
    {
        Left = left;
        Top = top;
        PartImgWidth = partImgWidth;
        PartImgHeight = partImgHeight;
        PerspectiveMatrix = perspectiveMatrix;
        HasPerspective = hasPerspective;
        Rotated90 = rotated90;
    }
}