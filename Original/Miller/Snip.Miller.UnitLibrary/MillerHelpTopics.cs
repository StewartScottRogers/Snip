using Snip.Miller.Help;
using Snip.Miller.VerbWiring;

namespace Snip.Miller;

/// <summary>
/// The topics of <c>mlr help</c> in mlr 6.24.0 that snip has ported. A topic that lists what Miller has (<c>topics</c>,
/// <c>list-verbs</c>) is printed whole; one that describes the parts one by one (<c>flags</c>, <c>file-formats</c>) stops at the
/// first part snip has not ported, and answers that it is not yet ported, exit 2 (ADR-0269). <c>usage-verbs</c> and <c>verb</c>
/// would do the same, but every verb is ported.
/// </summary>
/// <param name="portedVerbs">The verbs snip has ported, by name.</param>
/// <param name="unportedFormats">The names of the file formats snip has not ported.</param>
/// <param name="isUnportedFlag">Tells whether snip has not ported the main flag of a name.</param>
/// <param name="heading">Gives the name that heads a part of the text (a verb, function, keyword, main flag or section) as it is written, with its colour if it has one.</param>
/// <param name="output">Standard output.</param>
/// <param name="error">Standard error.</param>
internal sealed class MillerHelpTopics(
    IReadOnlyDictionary<string, IMillerVerb> portedVerbs,
    IReadOnlyCollection<string> unportedFormats,
    Func<string, bool> isUnportedFlag,
    Func<string, string> heading,
    TextWriter output,
    TextWriter error)
{
    private const string VerbSeparator = "================================================================\n";

    /// <summary>The topics that take no argument and whose text snip prints whole, but for those <see cref="MillerTopicHelp"/> holds.</summary>
    private static readonly Dictionary<string, Func<Func<string, string>, string>> ListTexts = new(StringComparer.Ordinal)
    {
        ["list-verbs"] = _ => Lines(MillerVerbCatalogue.MillerVerbNames),
        ["list-functions"] = _ => Lines(MillerFunctionHelp.Names),
        ["list-function-classes"] = _ => Lines(MillerFunctionHelp.ClassNames),
        ["usage-functions"] = MillerFunctionHelp.AllUsages,
        ["usage-functions-by-class"] = MillerFunctionHelp.AllUsagesByClass,
        ["list-keywords"] = _ => Lines(MillerKeywordHelp.Names),
        ["usage-keywords"] = MillerKeywordHelp.AllUsages,
        ["list-separator-aliases"] = _ => MillerFlagHelp.SeparatorAliases(),
        ["list-separator-regex-aliases"] = _ => MillerFlagHelp.SeparatorRegexAliases(),
    };

    /// <summary>
    /// The other topics mlr has, most of them for making its documents. Any other word is a name to search for, so a topic that is neither
    /// answered nor in here would be reported as not found. A unit test runs each of these and fails when one is answered: remove it here then.
    /// </summary>
    internal static readonly IReadOnlyList<string> NotYetPortedTopics =
    [
        "auxents",
        "terminals",
        "flag-table-nil-check",
        "list-flag-sections",
        "list-flags-for-section",
        "list-functions-as-paragraph",
        "list-functions-as-table",
        "list-keywords-as-paragraph",
        "list-verbs-as-paragraph",
        "print-info-for-section",
        "show-headline-for-flag",
        "show-help-for-flag",
        "show-help-for-section",
        "show-help-for-section-via-downdash",
    ];

    /// <summary>Answers <c>mlr help</c> with one or more words.</summary>
    /// <param name="topic">The word after <c>help</c>: <c>find</c>, a topic, or a name to search for.</param>
    /// <param name="names">The words after it.</param>
    /// <returns>The exit code.</returns>
    public int Answer(string topic, IReadOnlyList<string> names)
    {
        if (topic == "find")
        {
            return this.Search().ForPartsOfNames(names);
        }

        return this.TopicWithoutArguments(topic) is Func<int> answer
            ? names.Count == 0 ? answer() : this.Write($"mlr help {topic} takes no additional argument.\n")
            : this.AnswerAboutNames(topic, names);
    }

    private Func<int>? TopicWithoutArguments(string topic) => topic switch
    {
        "usage-verbs" => this.UsageOfEveryVerb,
        "file-formats" => this.FileFormats,
        "flags" => this.EveryFlagSection,
        _ when MillerFlagHelp.Sections.FirstOrDefault(section => section.Topic == topic) is MillerFlagHelpSection section => () => this.FlagSection(section, string.Empty),
        _ when ListTexts.TryGetValue(topic, out Func<Func<string, string>, string>? text) => () => this.Write(text(heading)),
        _ when MillerTopicHelp.Text(topic) is string fixedText => () => this.Write(fixedText),
        _ => null,
    };

    private int AnswerAboutNames(string topic, IReadOnlyList<string> names)
    {
        Func<string, int>? answer = this.TopicAboutOneName(topic);
        if (answer is null)
        {
            return NotYetPortedTopics.Contains(topic)
                ? MillerHelp.NotYetPorted(string.Join(' ', ["mlr help", topic, .. names]), error)
                : this.Search().ForNames([topic, .. names]);
        }

        if (names.Count == 0)
        {
            return this.Write($"mlr help {topic} takes at least one required argument.\n");
        }

        return UntilUnported(answer, names);
    }

    private MillerHelpSearch Search() => new(portedVerbs, isUnportedFlag, heading, output, error);

    private Func<string, int>? TopicAboutOneName(string topic) => topic switch
    {
        "verb" => this.Verb,
        "function" => this.Function,
        "keyword" => this.Keyword,
        "flag" => this.FlagAfterAnEmptyLineButTheFirst(),
        "list-functions-in-class" => this.FunctionsInClass,
        _ => null,
    };

    private static int UntilUnported<T>(Func<T, int> answer, IEnumerable<T> parts) => parts.Select(answer).FirstOrDefault(exitCode => exitCode != 0);

    private int UsageOfEveryVerb()
    {
        List<string> usages = [];
        foreach (string name in MillerVerbCatalogue.MillerVerbNames)
        {
            if (!portedVerbs.TryGetValue(name, out IMillerVerb? verb))
            {
                this.Write(string.Join('\n', usages));
                return MillerHelp.NotYetPorted($"verb {name}", error);
            }

            usages.Add($"{VerbSeparator}{heading(name)}\n{verb.Usage}");
        }

        return this.Write(string.Join('\n', usages) + VerbSeparator);
    }

    private int FileFormats()
    {
        foreach ((string format, string text) in MillerTopicHelp.FileFormats)
        {
            if (unportedFormats.Contains(format))
            {
                return MillerHelp.NotYetPorted($"the {format} format", error);
            }

            this.Write(text);
        }

        return 0;
    }

    private int EveryFlagSection()
    {
        string emptyLineBetween = string.Empty;
        return UntilUnported(
            section =>
            {
                this.Write(emptyLineBetween);
                emptyLineBetween = "\n";
                return this.FlagSection(section, "\n");
            },
            MillerFlagHelp.Sections);
    }

    /// <summary>Prints a section up to its first unported flag. mlr puts an empty line after the heading in <c>help flags</c> only.</summary>
    private int FlagSection(MillerFlagHelpSection section, string afterHeading)
    {
        this.Write($"{heading(section.Heading)}\n{afterHeading}{section.Introduction}");
        return UntilUnported(flag => isUnportedFlag(flag.Name) ? this.UnportedFlag(flag.Name) : this.Write(heading(flag.PaddedNames) + flag.Description), section.Flags);
    }

    private Func<string, int> FlagAfterAnEmptyLineButTheFirst()
    {
        string emptyLineBetween = string.Empty;
        return name =>
        {
            if (isUnportedFlag(name))
            {
                return this.UnportedFlag(name);
            }

            this.Write(emptyLineBetween + MillerFlagHelp.Usage(name));
            emptyLineBetween = "\n";
            return 0;
        };
    }

    private int UnportedFlag(string name) => MillerHelp.NotYetPorted($"main flag {name}", error);

    private int Verb(string name)
    {
        if (portedVerbs.TryGetValue(name, out IMillerVerb? verb))
        {
            return this.Write(heading(name) + "\n" + verb.Usage);
        }

        return MillerVerbCatalogue.MillerVerbNames.Contains(name)
            ? MillerHelp.NotYetPorted($"verb {name}", error)
            : this.Write($"mlr: verb \"{name}\" not found. Please use \"mlr help list-verbs\" for a list.\n");
    }

    private int Function(string name)
    {
        string? usage = MillerFunctionHelp.Usage(name, heading);
        (usage is null ? error : output).Write(usage ?? $"Function \"{name}\" not found.\n");
        return 0;
    }

    private int FunctionsInClass(string name) => this.Write(Lines(MillerFunctionHelp.NamesInClass(name)));

    private int Keyword(string name) => this.Write(MillerKeywordHelp.Usage(name, heading) ?? $"mlr: unrecognized keyword \"{name}\".\n");

    private int Write(string text)
    {
        output.Write(text);
        return 0;
    }

    private static string Lines(IEnumerable<string> names) => string.Concat(names.Select(name => name + "\n"));
}
