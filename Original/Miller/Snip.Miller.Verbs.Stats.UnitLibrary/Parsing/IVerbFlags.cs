using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Stats.Parsing;

/// <summary>One verb's flags as they are read: each flag in turn, then the transformer they make.</summary>
internal interface IVerbFlags
{
    /// <summary>Takes one flag and reads its value, if it has one, from <paramref name="cursor"/>.</summary>
    /// <param name="flag">The flag, e.g. <c>-g</c>.</param>
    /// <param name="cursor">Where the flag's value is read from.</param>
    /// <exception cref="VerbFlagException">The flag is not one of the verb's, or its value is missing or bad.</exception>
    void Apply(string flag, VerbArgumentCursor cursor);

    /// <summary>Checks the flags taken together and makes the transformer.</summary>
    /// <returns>The transformer.</returns>
    /// <exception cref="VerbFlagException">The flags do not go together, or a required one is missing.</exception>
    IRecordTransformer Build();
}
