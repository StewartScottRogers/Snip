namespace Snip.Miller.Verbs.Output;

/// <summary>Takes main flags off a verb's arguments and keeps them, with their values, for the verb's record writers.</summary>
/// <param name="arguments">The whole argument list.</param>
/// <param name="mainFlags">The main flags.</param>
internal sealed class MainFlagCollector(IReadOnlyList<string> arguments, IVerbMainFlags mainFlags)
{
    private readonly List<string> taken = [];

    /// <summary>Gets the flags taken, each with its values, in order.</summary>
    public IReadOnlyList<string> Taken => this.taken;

    /// <summary>Reads the main flag the cursor is at, and moves the cursor past it when it is one.</summary>
    /// <param name="cursor">The cursor.</param>
    /// <returns>What reading it gave.</returns>
    public VerbMainFlag Take(VerbArgumentCursor cursor)
    {
        VerbMainFlag flag = mainFlags.Read(arguments, cursor.Index);
        while (cursor.Index < flag.NextArgumentIndex)
        {
            this.taken.Add(cursor.Current);
            cursor.Advance();
        }

        return flag;
    }
}
