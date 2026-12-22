namespace Snip.SideEffects;

/// <summary>
/// A closed <see cref="SideEffectGate"/> refused to start a program or to change a file. It derives from
/// <see cref="Exception"/> alone, so code that expects an <see cref="IOException"/> does not take it for one and carry on.
/// </summary>
/// <param name="refusal">What was refused, such as <c>refused to start the program "sh"</c>.</param>
public sealed class SideEffectRefusedException(string refusal) : Exception(refusal);
