namespace Snip.Ripgrep.Matcher.Pcre2.Backtracking;

/// <summary>One step of a pattern written for <see cref="Pcre2Machine"/>. It is not changed once the program is written.</summary>
internal abstract class Pcre2Instruction
{
    /// <summary>Does the step.</summary>
    /// <param name="machine">What is matching; its <see cref="Pcre2Machine.Next"/> is the instruction after this one.</param>
    /// <returns>Whether matching can go on; else it goes back.</returns>
    public abstract bool Run(Pcre2Machine machine);
}
