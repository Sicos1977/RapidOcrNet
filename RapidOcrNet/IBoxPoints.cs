using SkiaSharp;

namespace RapidOcrNet;

public interface IBoxPoints
{
    SKPointI[] BoxPoints { get; }
}