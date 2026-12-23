namespace Snip.Miller.Verbs.Output;

/// <summary>mlr 6.24.0's <c>tee</c>: its flags, its usage and its catalogue entry (<c>pkg/transformers/tee.go</c>).</summary>
internal static class TeeVerb
{
    private const string Name = "tee";

    private static readonly string Usage = """
        Usage: mlr tee [options] {filename}
        Options:
        -a        Append to existing file, if any, rather than overwriting.
        -p        Treat filename as a pipe-to command.
        -h|--help Show this message.
        Any of the output-format command-line flags (see mlr -h). Example: using
          mlr --icsv --opprint put '...' then tee --ojson ./mytap.dat then stats1 ...
        the input is CSV, the output is pretty-print tabular, but the tee-file output
        is written in JSON format.

        """.ReplaceLineEndings("\n");

    private static readonly Dictionary<string, VerbFlagHandler<Settings>> Flags = new(StringComparer.Ordinal)
    {
        ["-a"] = WriteTo(Target.AppendedFile),
        ["-p"] = WriteTo(Target.Command),
    };

    private enum Target
    {
        File,
        AppendedFile,
        Command,
    }

    /// <summary>Gets the verb's catalogue entry.</summary>
    public static OutputVerbEntry Entry { get; } = new(Name, Usage, Parse);

    private static VerbFlagHandler<Settings> WriteTo(Target target) => (settings, _, _) =>
    {
        settings.Target = target;
        return null;
    };

    private static OutputVerbParse Parse(IReadOnlyList<string> arguments, int verbIndex, IVerbMainFlags mainFlags)
    {
        VerbArgumentCursor cursor = new(Name, arguments, verbIndex);
        Settings settings = new();
        MainFlagCollector writerFlags = new(arguments, mainFlags);
        VerbParseResult? stop = OutputVerbFlagLoop.Run(cursor, settings, Flags, Usage, writerFlags, flag => $"option \"{flag}\" not recognized");
        if (stop is not null)
        {
            return OutputVerbParse.Stopped(stop);
        }

        if (cursor.AtEnd)
        {
            return OutputVerbParse.Stopped(cursor.Error("filename or command required"));
        }

        string name = cursor.Current;
        return OutputVerbParse.Parsed(cursor.Index + 1, writerFlags.Taken, (outputs, _) => Construct(settings.Target, name, outputs));
    }

    private static TeeTransformer Construct(Target target, string name, IVerbOutputs outputs)
    {
        try
        {
            return target switch
            {
                Target.Command => new TeeTransformer(outputs.StartCommand(name), "| " + name),
                Target.AppendedFile => new TeeTransformer(outputs.OpenFile(name, append: true), ">> " + name),
                _ => new TeeTransformer(outputs.OpenFile(name, append: false), "> " + name),
            };
        }
        catch (IOException exception)
        {
            throw new OutputVerbStoppedException($"mlr: {exception.Message}\n", exception);
        }
    }

    private sealed class Settings
    {
        public Target Target { get; set; }
    }
}
