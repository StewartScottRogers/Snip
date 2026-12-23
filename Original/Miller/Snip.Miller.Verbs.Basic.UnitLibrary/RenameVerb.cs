using Snip.GoRegex;

namespace Snip.Miller.Verbs.Basic;

/// <summary>Miller's <c>rename</c> verb (<c>transformers/rename.go</c>): renames fields by name or by regex.</summary>
public static class RenameVerb
{
    /// <summary>Gets <c>mlr rename --help</c>'s text, measured from mlr 6.24.0.</summary>
    public static string Usage { get; } = """
        Usage: mlr rename [options] {old1,new1,old2,new2,...}
        Renames specified fields.
        Options:
        -r        Treat old field names as regular expressions. "ab", "a.*b" will match
                  any field name containing the substring "ab" or matching "a.*b",
                  respectively; anchors of the form "^ab$", "^a.*b$" may be used. New
                  field names may be plain strings, or may contain capture groups of the
                  form "\1" through "\9". Wrapping the regex in double quotes is
                  optional, but is required if you wish to follow it with 'i' to
                  indicate case-insensitivity.
        -g        Do global replacement within each field name rather than first-match
                  replacement.
        -h|--help Show this message.
        Examples:
        mlr rename old_name,new_name
        mlr rename old_name_1,new_name_1,old_name_2,new_name_2
        mlr rename -r 'Date_[0-9]+,Date'  Rename all such fields to be "Date"
        mlr rename -r '"Date_[0-9]+",Date' Same
        mlr rename -r 'Date_([0-9]+).*,\1' Rename all such fields to be of the form 20151015
        mlr rename -r '"name"i,Name'       Rename "name", "Name", "NAME", etc. to "Name"

        """.ReplaceLineEndings("\n");

    /// <summary>Gets the verb's registration entry.</summary>
    public static BasicVerb Verb { get; } = new("rename", Usage, Parse);

    /// <summary>Parses <c>rename</c>'s flags and its list of old and new names.</summary>
    /// <param name="arguments">The command line after the program name, bundled flags split.</param>
    /// <param name="verbIndex">The index of <c>rename</c> in <paramref name="arguments"/>.</param>
    /// <returns>The transformer and where its arguments end, or the help or error.</returns>
    public static VerbParse Parse(IReadOnlyList<string> arguments, int verbIndex) =>
        VerbArguments.Run(arguments, verbIndex, Usage, ParseFlags);

    private static VerbParse ParseFlags(VerbArguments flags)
    {
        bool regexes = false;
        bool global = false;
        while (flags.TryTakeFlag(out string flag))
        {
            switch (flag)
            {
                case "-r":
                    regexes = true;
                    break;
                case "-g":
                    global = true;
                    break;
                default:
                    throw flags.NotRecognized(flag);
            }
        }

        string list = flags.Peek() ?? throw flags.Error("old1,new1,old2,new2,... required");
        IReadOnlyList<string> names = VerbArguments.SplitList(list);
        if (names.Count % 2 != 0)
        {
            throw flags.Error("names string must have even length");
        }

        flags.Skip();
        List<KeyValuePair<string, string>> pairs = Pairs(names);
        return flags.Parsed(regexes || global ? new RenameByRegexTransformer(CompileAll(pairs), global) : new RenameTransformer(pairs));
    }

    /// <summary>Pairs old and new names as Miller's ordered map does: a repeated old name keeps its first place and takes its last new name.</summary>
    private static List<KeyValuePair<string, string>> Pairs(IReadOnlyList<string> names)
    {
        List<KeyValuePair<string, string>> pairs = [];
        for (int i = 0; i < names.Count; i += 2)
        {
            int existing = pairs.FindIndex(pair => pair.Key == names[i]);
            KeyValuePair<string, string> pair = new(names[i], names[i + 1]);
            if (existing >= 0)
            {
                pairs[existing] = pair;
            }
            else
            {
                pairs.Add(pair);
            }
        }

        return pairs;
    }

    private static List<KeyValuePair<CompiledGoRegex, string>> CompileAll(List<KeyValuePair<string, string>> pairs)
    {
        try
        {
            return [.. pairs.Select(pair => new KeyValuePair<CompiledGoRegex, string>(MillerRegex.Compile(pair.Key), pair.Value))];
        }
        catch (ArgumentException exception)
        {
            throw new VerbParseStop(VerbParse.Failed("mlr: " + exception.Message));
        }
    }
}
