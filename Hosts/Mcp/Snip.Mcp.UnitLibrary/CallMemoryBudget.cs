namespace Snip.Mcp;

/// <summary>
/// Shares out the memory that the tool calls in progress may hold together, so that a call that needs much fails by itself
/// (ADR-0353). Any thread may take a share.
/// </summary>
/// <remarks>
/// The budget is three quarters of what is free when a call comes while none is in progress, and stays so until none is again.
/// Up to half of it is kept as one <see cref="MinimumShare"/> for each call that may be in progress, so that calls that need
/// much leave room for ordinary ones. A call gets one of those and half of what is left of the rest.
/// </remarks>
/// <param name="measureFree">Tells how many bytes the computer, or the container the server runs in, has free now.</param>
/// <param name="calls">The most calls in progress at once.</param>
public sealed class CallMemoryBudget(Func<long> measureFree, int calls)
{
    /// <summary>The most bytes one call gets.</summary>
    public const long MaximumShare = 2048L * 1024 * 1024;

    /// <summary>The fewest bytes a call is started with.</summary>
    public const long MinimumShare = 32L * 1024 * 1024;

    private readonly Lock _lock = new();

    private int _shares;

    private long _kept;

    private long _rest;

    /// <summary>Takes a share for one call.</summary>
    /// <returns>The share, which is free again once disposed, or <see langword="null"/> when too little is free.</returns>
    public CallMemoryShare? TryTake()
    {
        lock (_lock)
        {
            if (_shares == 0)
            {
                long total = measureFree() / 4 * 3;
                _kept = Math.Min(total / 2, calls * MinimumShare);
                _rest = total - _kept;
            }

            long kept = Math.Min(_kept, MinimumShare);
            long rest = Math.Min(_rest / 2, MaximumShare - kept);
            if (kept + rest < MinimumShare)
            {
                return null;
            }

            _shares++;
            _kept -= kept;
            _rest -= rest;
            return new CallMemoryShare(kept + rest, () => GiveBack(kept, rest));
        }
    }

    private void GiveBack(long kept, long rest)
    {
        lock (_lock)
        {
            _shares--;
            _kept += kept;
            _rest += rest;
        }
    }
}
