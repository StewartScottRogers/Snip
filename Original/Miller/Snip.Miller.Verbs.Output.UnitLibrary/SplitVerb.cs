namespace Snip.Miller.Verbs.Output;

/// <summary>mlr 6.24.0's <c>split</c>: its flags, its usage and its catalogue entry (<c>pkg/transformers/split.go</c>).</summary>
internal static class SplitVerb
{
    private const string Name = "split";

    private static readonly string Usage = """
        Usage: mlr split [options] {filename}
        Options:
        -n {n}       Cap output file sizes at N records.
        -m {m}       Produce M files, round-robining records among them.
        -g {a,b,c}   Write separate files with records having distinct values for the
                     specified field names.
        --prefix {p} Output filename prefix. Default "split".
        --suffix {s} Output filename suffix. Default is from the output format, e.g.
                     "csv".
        --folder {f} Output directory. Default is current directory.
        -a           Append to existing files rather than overwriting.
        -v           Send records downstream as well as splitting to files.
        -e           Do NOT URL-escape names of output files.
        -j {J}       String used to join filename parts. Default "_".
        -h|--help    Show this message.
        Exactly one of -m, -n, or -g must be supplied.
        Any of the output-format command-line flags (see mlr -h). For example, using
          mlr --icsv --from myfile.csv split --ojson -n 1000
        the input is CSV, but the output files are JSON.

        Examples: Suppose myfile.csv has 1,000,000 records.

        100 output files, 10,000 records each. First 10,000 records in split_1.csv, next in split_2.csv, etc.
          mlr --csv --from myfile.csv split -n 10000

        10 output files, 100,000 records each. Records 1,11,21,etc in split_1.csv, records 2,12,22, etc in split_2.csv, etc.
          mlr --csv --from myfile.csv split -m 10
        Same, but with JSON output.
          mlr --csv --from myfile.csv split -m 10 -o json

        Same but instead of split_1.csv, split_2.csv, etc. there are test_1.dat, test_2.dat, etc.
          mlr --csv --from myfile.csv split -m 10 --prefix test --suffix dat
        Same, but written to the /tmp/ directory.
          mlr --csv --from myfile.csv split -m 10 --prefix /tmp/test --suffix dat
        Or using --folder:
          mlr --csv --from myfile.csv split -m 10 --folder /tmp --prefix test --suffix dat

        If the shape field has values triangle and square, then there will be split_triangle.csv and split_square.csv.
          mlr --csv --from myfile.csv split -g shape

        If the color field has values yellow and green, and the shape field has values triangle and square,
        then there will be split_yellow_triangle.csv, split_yellow_square.csv, etc.
          mlr --csv --from myfile.csv split -g color,shape

        See also the "tee" DSL function which lets you do more ad-hoc customization.

        """.ReplaceLineEndings("\n");

    private static readonly Dictionary<string, VerbFlagHandler<SplitSettings>> Flags = new(StringComparer.Ordinal)
    {
        ["-n"] = (settings, _, cursor) =>
        {
            settings.CapsFileSize = true;
            return cursor.TakeInt(count => settings.Count = count);
        },
        ["-m"] = (settings, _, cursor) =>
        {
            settings.DealsOut = true;
            return cursor.TakeInt(count => settings.Count = count);
        },
        ["-g"] = (settings, flag, cursor) => cursor.TakeNames(flag, names => settings.GroupByNames = names),
        ["--prefix"] = (settings, flag, cursor) => cursor.TakeText(flag, value => settings.Prefix = value),
        ["--suffix"] = (settings, flag, cursor) => cursor.TakeText(flag, value => settings.Suffix = value),
        ["--folder"] = (settings, flag, cursor) => cursor.TakeText(flag, value => settings.Folder = value),
        ["-j"] = (settings, flag, cursor) => cursor.TakeText(flag, value => settings.Joiner = value),
        ["-a"] = Switch(settings => settings.Appends = true),
        ["-v"] = Switch(settings => settings.PassesRecordsOn = true),
        ["-e"] = Switch(settings => settings.EscapesValues = false),
    };

    /// <summary>Gets the verb's catalogue entry.</summary>
    public static OutputVerbEntry Entry { get; } = new(Name, Usage, Parse);

    private static VerbFlagHandler<SplitSettings> Switch(Action<SplitSettings> set) => (settings, _, _) =>
    {
        set(settings);
        return null;
    };

    private static OutputVerbParse Parse(IReadOnlyList<string> arguments, int verbIndex, IVerbMainFlags mainFlags)
    {
        VerbArgumentCursor cursor = new(Name, arguments, verbIndex);
        SplitSettings settings = new();
        MainFlagCollector writerFlags = new(arguments, mainFlags);
        VerbParseResult? stop = OutputVerbFlagLoop.Run(cursor, settings, Flags, Usage, writerFlags, _ => "output format not recognized")
            ?? CheckMode(cursor, settings.ModeCount);
        return stop is null
            ? OutputVerbParse.Parsed(cursor.Index, writerFlags.Taken, (outputs, surroundings) => Construct(settings, outputs, surroundings))
            : OutputVerbParse.Stopped(stop);
    }

    // mlr's messages name -s where they mean -m.
    private static VerbParseResult? CheckMode(VerbArgumentCursor cursor, int modeCount) => modeCount switch
    {
        0 => cursor.Error("-n, -g, or -s is required"),
        1 => null,
        _ => cursor.Error("-n, -g, and -s are mutually exclusive"),
    };

    private static SplitTransformer Construct(SplitSettings settings, IVerbOutputs outputs, VerbSurroundings surroundings)
    {
        if (settings.Folder.Length > 0)
        {
            CreateFolder(settings.Folder, outputs);
        }

        VerbBuiltInFunction textOf = surroundings.FindFunction("string", 1);
        SplitFileNames names = new(settings, settings.Suffix ?? outputs.FormatName, value => textOf(value).OutputText);
        return new SplitTransformer(Writer(settings, names, outputs, surroundings.StandardError), settings.PassesRecordsOn);
    }

    private static ISplitWriter Writer(SplitSettings settings, SplitFileNames names, IVerbOutputs outputs, TextWriter standardError)
    {
        if (settings.CapsFileSize)
        {
            return new SplitBySizeWriter(outputs, names, settings.Count, settings.Appends);
        }

        long recordsSeen = 0;
        Func<MillerMap, string> nameFor = settings.GroupByNames is { } groupByNames
            ? record => names.OfGroup(record, groupByNames)
            : _ => names.OfNumber(1 + (recordsSeen++ % SplitCount.NotZero(settings.Count)));
        return new SplitByNameWriter(new OpenSplitFiles(outputs, settings.Appends), nameFor, standardError);
    }

    private static void CreateFolder(string folder, IVerbOutputs outputs)
    {
        try
        {
            outputs.CreateFolder(folder);
        }
        catch (IOException exception)
        {
            throw new OutputVerbStoppedException($"mlr split: could not create output folder {folder}: {exception.Message}\n", exception);
        }
    }
}
