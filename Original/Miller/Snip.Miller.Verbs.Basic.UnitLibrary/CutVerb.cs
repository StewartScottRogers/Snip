using System.Text.RegularExpressions;

namespace Snip.Miller.Verbs.Basic;

/// <summary>Miller's <c>cut</c> verb (<c>transformers/cut.go</c>): keeps or drops named fields, or fields matching regexes.</summary>
public static class CutVerb
{
    /// <summary>Gets <c>mlr cut --help</c>'s text, measured from mlr 6.24.0.</summary>
    public static string Usage { get; } = """
        Usage: mlr cut [options]
        Passes through input records with specified fields included/excluded.
        Options:
        -f {a,b,c}      Comma-separated field names to include or exclude, e.g. a,b,c.
        -o              Retain fields in the order specified by -f rather than in
                        input-record order.
        -x|--complement Exclude, rather than include, the field names specified by -f.
        -r              Treat field names as regular expressions. "ab", "a.*b" will
                        match any field name containing the substring "ab" or matching
                        "a.*b", respectively; anchors of the form "^ab$", "^a.*b$" may
                        be used.
        -h|--help       Show this message.
        Examples:
          mlr cut -f hostname,status
          mlr cut -x -f hostname,status
          mlr cut -r -f '^status$,sda[0-9]'
          mlr cut -r -f '^status$,"sda[0-9]"'
          mlr cut -r -f '^status$,"sda[0-9]"i' (this is case-insensitive)

        """.ReplaceLineEndings("\n");

    /// <summary>Gets the verb's registration entry.</summary>
    public static BasicVerb Verb { get; } = new("cut", Usage, Parse);

    /// <summary>Parses <c>cut</c>'s flags.</summary>
    /// <param name="arguments">The command line after the program name, bundled flags split.</param>
    /// <param name="verbIndex">The index of <c>cut</c> in <paramref name="arguments"/>.</param>
    /// <returns>The transformer and where the flags end, or the help or error.</returns>
    public static VerbParse Parse(IReadOnlyList<string> arguments, int verbIndex) =>
        VerbArguments.Run(arguments, verbIndex, Usage, ParseFlags);

    private static VerbParse ParseFlags(VerbArguments flags)
    {
        IReadOnlyList<string>? fieldNames = null;
        bool argumentOrder = false;
        bool complement = false;
        bool regexes = false;
        while (flags.TryTakeFlag(out string flag))
        {
            switch (flag)
            {
                case "-f":
                    fieldNames = flags.TakeList(flag);
                    break;
                case "-o":
                    argumentOrder = true;
                    break;
                case "-x" or "--complement":
                    complement = true;
                    break;
                case "-r":
                    regexes = true;
                    break;
                default:
                    throw flags.NotRecognized(flag);
            }
        }

        if (fieldNames is null)
        {
            throw flags.Error("-f field names required");
        }

        IReadOnlyList<Regex>? compiled = regexes ? [.. fieldNames.Select(name => CompileOrStop(flags, name))] : null;
        return flags.Parsed(new CutTransformer(fieldNames, argumentOrder, complement, compiled));
    }

    private static Regex CompileOrStop(VerbArguments flags, string text)
    {
        try
        {
            return MillerRegex.Compile(text);
        }
        catch (ArgumentException)
        {
            throw flags.Error($"cannot compile regex [{text}]");
        }
    }
}
