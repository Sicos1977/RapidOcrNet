namespace RapidOcrNet;

/// <summary>
///     Identifies the character group used when building word boxes.
/// </summary>
internal enum WordType : byte
{
    /// <summary>
    ///     CJK text.
    /// </summary>
    Cn,

    /// <summary>
    ///     Latin or numeric text.
    /// </summary>
    EnNum
}