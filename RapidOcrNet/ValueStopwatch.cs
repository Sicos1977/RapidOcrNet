using System.Diagnostics;

namespace RapidOcrNet;

/// <summary>
///     Measures elapsed time without allocating a stopwatch instance.
/// </summary>
internal readonly struct ValueStopwatch
{
    #region Fields and Properties
    /// <summary>
    ///     The timestamp at which measurement started.
    /// </summary>
    private readonly long _startTimestamp;

    /// <summary>
    ///     Gets whether this stopwatch has been initialized.
    /// </summary>
    public bool IsActive => _startTimestamp != 0;

    /// <summary>
    ///     Gets the elapsed time in milliseconds.
    /// </summary>
    public double ElapsedMilliseconds => GetElapsedTime().TotalMilliseconds;
    #endregion

    #region Constructor
    /// <summary>
    ///     Initializes a stopwatch from a timestamp.
    /// </summary>
    private ValueStopwatch(long startTimestamp)
    {
        _startTimestamp = startTimestamp;
    }
    #endregion

    #region StartNew
    /// <summary>
    ///     Starts a stopwatch at the current timestamp.
    /// </summary>
    public static ValueStopwatch StartNew() => new ValueStopwatch(Stopwatch.GetTimestamp());
    #endregion

    #region GetElapsedTime
    /// <summary>
    ///     Calculates the duration between two timestamps.
    /// </summary>
    public static TimeSpan GetElapsedTime(long startingTimestamp, long endingTimestamp)
    {
        return Stopwatch.GetElapsedTime(startingTimestamp, endingTimestamp);
    }
    #endregion

    #region GetElapsedTime
    /// <summary>
    ///     Gets the time elapsed since this stopwatch started.
    /// </summary>
    public TimeSpan GetElapsedTime()
    {
        // Start timestamp can't be zero in an initialized ValueStopwatch. It would have to be literally the first thing
        // executed when the machine boots to be 0.
        // So it being 0 is a clear indication of default(ValueStopwatch)
        if (!IsActive) throw new InvalidOperationException("An uninitialized, or 'default', ValueStopwatch cannot be used to get elapsed time.");

        var end = Stopwatch.GetTimestamp();

        return GetElapsedTime(_startTimestamp, end);
    }
    #endregion
}