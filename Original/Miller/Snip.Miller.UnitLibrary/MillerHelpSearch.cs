using Snip.Miller.Help;
using Snip.Miller.VerbWiring;

namespace Snip.Miller;

/// <summary>
/// The searches of <c>mlr help</c> in mlr 6.24.0: <c>help {name}...</c> for main flags, verbs, DSL functions and DSL keywords of exactly
/// that name, and <c>help find {text}...</c> for those with the text in their name. Each prints what it finds in that order, a word at
/// a time, and stops at the first part snip has not ported, answering that it is not yet ported, exit 2 (ADR-0269).
/// </summary>
/// <param name="portedVerbs">The verbs snip has ported, by name.</param>
/// <param name="isUnportedFlag">Tells whether snip has not ported the main flag of a name.</param>
/// <param name="heading">Gives the name that heads a part of the text as it is written, with its colour if it has one.</param>
/// <param name="output">Standard output.</param>
/// <param name="error">Standard error.</param>
internal sealed class MillerHelpSearch(
    IReadOnlyDictionary<string, IMillerVerb> portedVerbs,
    Func<string, bool> isUnportedFlag,
    Func<string, string> heading,
    TextWriter output,
    TextWriter error)
{
    /// <summary>Answers <c>mlr help {name}...</c>.</summary>
    /// <param name="names">The names.</param>
    /// <returns>The exit code: 0 also when nothing has a name.</returns>
    public int ForNames(IEnumerable<string> names) => this.Print(
        names,
        this.PartsNamed,
        name => $"No help found for \"{name}\". Please try 'mlr help find {name}' for approximate match.\nSee also 'mlr help topics'.\n");

    /// <summary>Answers <c>mlr help find {text}...</c>.</summary>
    /// <param name="texts">The texts to look for in the names; the empty text is in every name.</param>
    /// <returns>The exit code: 0 also when a text is in no name, 1 without a text.</returns>
    public int ForPartsOfNames(IReadOnlyCollection<string> texts)
    {
        if (texts.Count == 0)
        {
            output.Write("mlr help find: need one or more things to search for.\n");
            return 1;
        }

        return this.Print(texts, this.PartsWithInTheirName, text => $"No help found for \"{text}\". See also 'mlr help topics'.\n");
    }

    private int Print(IEnumerable<string> words, Func<string, IEnumerable<FoundPart>> search, Func<string, string> notFound)
    {
        foreach (string word in words)
        {
            bool isFound = false;
            foreach (FoundPart part in search(word))
            {
                if (part.Unported is not null)
                {
                    return MillerHelp.NotYetPorted(part.Unported, error);
                }

                output.Write(part.Text);
                isFound |= part.CountsAsFound;
            }

            if (!isFound)
            {
                output.Write(notFound(word));
            }
        }

        return 0;
    }

    private IEnumerable<FoundPart> PartsNamed(string name)
    {
        if (MillerFlagHelp.Description(name) is string description)
        {
            yield return this.Flag(name, description, countsAsFound: true);
        }

        foreach (FoundPart part in this.VerbsFunctionsAndKeywords(candidate => candidate == name))
        {
            yield return part;
        }
    }

    // mlr prints the flags it finds, but then says that it found nothing unless a verb, function or keyword matches too.
    private IEnumerable<FoundPart> PartsWithInTheirName(string text) =>
        MillerFlagHelp.DescriptionsOfNamesWith(text)
            .Select(flag => this.Flag(flag.Key, flag.Value, countsAsFound: false))
            .Concat(this.VerbsFunctionsAndKeywords(candidate => candidate.Contains(text, StringComparison.Ordinal)));

    private IEnumerable<FoundPart> VerbsFunctionsAndKeywords(Func<string, bool> isWanted) =>
        MillerVerbCatalogue.MillerVerbNames.Where(isWanted).Select(this.Verb)
            .Concat(MillerFunctionHelp.Names.Where(isWanted).Select(name => new FoundPart(MillerFunctionHelp.Usage(name, heading))))
            .Concat(MillerKeywordHelp.Names.Where(isWanted).Select(name => new FoundPart(MillerKeywordHelp.Usage(name, heading))));

    private FoundPart Flag(string name, string description, bool countsAsFound) =>
        isUnportedFlag(name) ? new(null, $"main flag {name}") : new($"{heading(name)}\n{description}", CountsAsFound: countsAsFound);

    private FoundPart Verb(string name) =>
        portedVerbs.TryGetValue(name, out IMillerVerb? verb) ? new($"{heading(name)}\n{verb.Usage}") : new(null, $"verb {name}");

    /// <summary>A part of Miller that a search found.</summary>
    /// <param name="Text">What mlr prints about it, or <see langword="null"/> when snip has not ported it.</param>
    /// <param name="Unported">What snip has not ported, or <see langword="null"/> when it has.</param>
    /// <param name="CountsAsFound">Whether mlr leaves out that it found nothing.</param>
    private sealed record FoundPart(string? Text, string? Unported = null, bool CountsAsFound = true);
}
