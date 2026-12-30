namespace RapidOcrNet.Tests;

/// <summary>
///     A <see cref="FactAttribute" /> that skips itself when the PP-OCRv6 models it names are not on
///     disk. The condition is evaluated at discovery, which is the only point xUnit v2 offers —
///     <c>Assert.Skip</c> arrived in v3, and this project is on 2.9.
/// </summary>
internal sealed class V6FactAttribute : FactAttribute
{
    #region Constructor
    /// <summary>
    ///     Creates a fact that requires the specified model size.
    /// </summary>
    public V6FactAttribute(V6Size size)
    {
        Skip = V6Models.SkipReason(size);
    }
    #endregion
}