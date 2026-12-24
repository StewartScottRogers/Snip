namespace Snip.Composition.SideEffectAudit;

/// <summary>A call that can write a file, start a program or hide what it does, reached without asking <c>SideEffectGate</c>.</summary>
/// <param name="Method">The method that makes the call, as written in the source.</param>
/// <param name="Call">What it calls.</param>
/// <param name="Source">The source file and line.</param>
/// <param name="Route">The methods that lead to it, nearest first.</param>
internal sealed record UngatedSideEffect(string Method, string Call, string Source, string Route)
{
    public override string ToString() => $"{Source}: {Method} calls {Call}{(Route.Length == 0 ? string.Empty : $" (reached from {Route})")}";
}
