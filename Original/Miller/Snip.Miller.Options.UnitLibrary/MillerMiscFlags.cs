using static Snip.Miller.Options.MillerFlagBuilder;

namespace Snip.Miller.Options;

/// <summary>Miller's miscellaneous, flatten-unflatten and profiling flags.</summary>
/// <remarks>Lists hold at most four lambdas each: every non-capturing lambda adds a cached-delegate branch to the method that makes it.</remarks>
internal static class MillerMiscFlags
{
    /// <summary>Gets the sections' flags.</summary>
    public static IEnumerable<MillerFlag> Flags =>
    [
        .. SkippedFlags, .. FlattenFlags, .. FileListFlags, .. InputSourceFlags, .. ProcessFlags, .. FloatFormatFlags,
        .. IntegerFlags, .. InferenceFlags, .. RecordFlags,
    ];

    private static IEnumerable<MillerFlag> SkippedFlags =>
    [
        Skip("--cpuprofile", 2),
        Skip("--traceprofile", 1),
        Skip("-s", 2),
        Skip("--s-no-comment-strip", 2),
        Skip("--norc", 1),

    ];

    private static IEnumerable<MillerFlag> FlattenFlags =>
    [
        Valued("--flatsep", (o, v) => o.Writer.FlattenSeparator = MillerSeparatorNames.Separator(v), "--jflatsep"),
        Switch("--no-auto-flatten", o => o.Writer.AutoFlatten = false),
        Switch("--no-auto-unflatten", o => o.Writer.AutoUnflatten = false),
        Switch("--time", o => o.PrintElapsedTime = true),
    ];

    private static IEnumerable<MillerFlag> FileListFlags =>
    [
        new MillerFlag("--mfrom", [], input => ParseUntilDoubleDash(input, input.Options.FileNames)),
        new MillerFlag("--mload", [], input => ParseUntilDoubleDash(input, input.Options.DslPreloadFileNames)),
        new MillerFlag("--files", [], ParseFiles),
        Valued("--profile", (_, _) => { }, "-P"),
    ];

    private static IEnumerable<MillerFlag> InputSourceFlags =>
    [
        Switch("-n", o => o.NoInput = true),
        Switch("-I", o => o.DoInPlace = true),
        Valued("--from", (o, v) => o.FileNames.Add(v)),
        Valued("--load", (o, v) => o.DslPreloadFileNames.Add(v)),
    ];

    private static IEnumerable<MillerFlag> ProcessFlags =>
    [
        Switch("--errors-json", o => o.ErrorsJson = true),
        Switch("--no-shell", o => o.NoShell = true),
        Switch("-x", o => o.Writer.FailOnDataError = true),
        Valued("--tz", (o, v) => o.TimeZone = v),
    ];

    private static IEnumerable<MillerFlag> FloatFormatFlags =>
    [
        FloatFormat("--ofmt", "", ""),
        FloatFormat("--ofmte", "%.", "e"),
        FloatFormat("--ofmtf", "%.", "f"),
        FloatFormat("--ofmtg", "%.", "g"),
    ];

    private static IEnumerable<MillerFlag> IntegerFlags =>
    [
        Checked("--nr-progress-mod", (o, v) => PositiveInteger("--nr-progress-mod", v, n => o.NrProgressMod = n)),
        Checked("--records-per-batch", (o, v) => PositiveInteger("--records-per-batch", v, n => o.Reader.RecordsPerBatch = n)),
        Checked("--seed", Seed),
    ];

    private static IEnumerable<MillerFlag> InferenceFlags =>
    [
        Inference("--infer-none", MillerTypeInference.StringOnly, "-S"),
        Inference("--infer-int-as-float", MillerTypeInference.IntAsFloat, "-A"),
        Inference("--infer-octal", MillerTypeInference.OctalAsInt, "-O"),
    ];

    private static IEnumerable<MillerFlag> RecordFlags =>
    [
        HashRecords("--hash-records", true),
        HashRecords("--no-hash-records", false),
        Flush("--fflush", true),
        Flush("--no-fflush", false),
        Switch("--no-dedupe-field-names", o => o.Reader.DedupeFieldNames = false),
    ];

    private static MillerFlag FloatFormat(string name, string prefix, string suffix)
        => Valued(name, (o, v) => o.Writer.FloatOutputFormat = prefix + v + suffix);

    private static MillerFlag Inference(string name, MillerTypeInference inference, string altName)
        => Switch(name, o => o.TypeInference = inference, altName);

    private static MillerFlag HashRecords(string name, bool hash)
        => Switch(name, o => o.HashRecords = hash);

    private static MillerFlag Flush(string name, bool flush)
        => Switch(name, o =>
        {
            o.Writer.FlushOnEveryRecord = flush;
            o.Writer.FlushOnEveryRecordWasSpecified = true;
        });

    private static string? PositiveInteger(string flag, string value, Action<long> set)
    {
        if (!MillerIntegerText.TryParse(value, out long number) || number <= 0)
        {
            return MillerOptionMessages.NotPositiveInteger(flag, value);
        }

        set(number);
        return null;
    }

    private static string? Seed(MillerOptions options, string value)
    {
        if (!MillerIntegerText.TryParse(value, out long seed))
        {
            return $"mlr: --seed argument must be a decimal or hexadecimal integer; got \"{value}\".\nPlease run \"mlr --help\" for detailed usage information.";
        }

        options.RandomSeed = seed;
        return null;
    }

    private static MillerFlagResult ParseUntilDoubleDash(MillerFlagInput input, List<string> names)
    {
        if (!input.HasValue)
        {
            return MillerFlagResult.Error(MillerOptionMessages.MissingArgument(input.Flag));
        }

        int index = input.Index + 1;
        while (index < input.Arguments.Count && input.Arguments[index] != "--")
        {
            names.Add(input.Arguments[index]);
            index++;
        }

        return index < input.Arguments.Count
            ? MillerFlagResult.Advance(index + 1)
            : MillerFlagResult.Error($"mlr: \"{input.Flag}\" must be terminated by \"--\".");
    }

    private static MillerFlagResult ParseFiles(MillerFlagInput input)
    {
        if (!input.HasValue)
        {
            return MillerFlagResult.Error(MillerOptionMessages.MissingArgument(input.Flag));
        }

        MillerFileRead read = input.ReadFile(input.Value);
        if (read.Contents is null)
        {
            return MillerFlagResult.Error("mlr: " + read.ErrorText);
        }

        input.Options.FileNames.AddRange(MillerLines.CompleteLines(read.Contents));
        return MillerFlagResult.Advance(input.Index + 2);
    }
}
