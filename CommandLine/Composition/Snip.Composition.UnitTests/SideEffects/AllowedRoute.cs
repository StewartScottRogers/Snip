namespace Snip.Composition.SideEffects;

/// <summary>Members a type may use without going through the gate.</summary>
/// <param name="Reason">Why the uses are let through.</param>
/// <param name="Caller">The type's full name.</param>
/// <param name="Members">The members, each with its type: <c>native.lstat</c>.</param>
internal sealed record AllowedRoute(string Reason, string Caller, params string[] Members)
{
    /// <summary>Gets each use as <see cref="CompiledCall.Route"/> writes it.</summary>
    public IEnumerable<string> Routes => Members.Select(member => $"{Caller} -> {member}");
}
