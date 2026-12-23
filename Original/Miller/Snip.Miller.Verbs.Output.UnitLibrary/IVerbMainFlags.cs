namespace Snip.Miller.Verbs.Output;

/// <summary>Miller's main flag table, any flag of which <c>tee</c> and <c>split</c> take among their own.</summary>
public interface IVerbMainFlags
{
    /// <summary>Reads the main flag at <paramref name="index"/>.</summary>
    /// <param name="arguments">The command line.</param>
    /// <param name="index">The index of the flag.</param>
    /// <returns>How far the flag reaches, or why it is not good.</returns>
    VerbMainFlag Read(IReadOnlyList<string> arguments, int index);
}
