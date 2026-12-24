namespace Snip.Mcp;

/// <summary>The part of a <see cref="CallMemoryBudget"/> one tool call holds until it is disposed.</summary>
/// <param name="bytes">Its size.</param>
/// <param name="giveBack">Returns it to the budget.</param>
public sealed class CallMemoryShare(long bytes, Action giveBack) : IDisposable
{
    private Action? _giveBack = giveBack;

    /// <summary>Gets the most bytes the call's command may hold.</summary>
    public long Bytes => bytes;

    /// <inheritdoc/>
    public void Dispose() => Interlocked.Exchange(ref _giveBack, null)?.Invoke();
}
