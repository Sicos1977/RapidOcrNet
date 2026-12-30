namespace RapidOcrNet.Tests;

/// <summary>
///     <see cref="TheoryAttribute" /> counterpart of <see cref="V6FactAttribute" />. Skips the whole
///     theory, every row of it: xUnit v2 has no way to skip an individual <c>MemberData</c> row, so a
///     theory whose rows differ in what they need has to be split into one test per model set.
/// </summary>
internal sealed class V6TheoryAttribute : TheoryAttribute
{
    #region Constructor
    /// <summary>
    ///     Creates a theory that requires the specified model size.
    /// </summary>
    public V6TheoryAttribute(V6Size size)
    {
        Skip = V6Models.SkipReason(size);
    }
    #endregion
}