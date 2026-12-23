namespace Snip.SideEffects;

/// <summary>The time during which <see cref="SideEffectGate"/> refuses, and what it refused first.</summary>
public sealed class SideEffectRefusalScope : IDisposable
{
    private readonly Action end;
    private string? firstRefusal;

    /// <summary>Initializes a new instance of the <see cref="SideEffectRefusalScope"/> class.</summary>
    /// <param name="end">Puts back what was in force before.</param>
    internal SideEffectRefusalScope(Action end) => this.end = end;

    /// <summary>Gets the first refusal's reason, or <see langword="null"/> when nothing was refused.</summary>
    public string? FirstRefusal => Volatile.Read(ref firstRefusal);

    /// <summary>Stops refusing in the caller. Work it started that still runs stays refused.</summary>
    public void Dispose() => end();

    /// <summary>Refuses one side effect and keeps the first reason, from any thread.</summary>
    /// <param name="sideEffect">What was asked for, such as <c>running 'sort'</c>.</param>
    /// <returns>The reason.</returns>
    internal string Refuse(string sideEffect)
    {
        string refusal = $"{sideEffect} is not allowed here";
        _ = Interlocked.CompareExchange(ref firstRefusal, refusal, null);
        return refusal;
    }
}
