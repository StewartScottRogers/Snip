namespace Snip.Miller.Verbs.Records;

/// <summary>mlr 6.24.0's <c>seqgen</c>: its flags, its usage and its catalogue entry (<c>pkg/transformers/seqgen.go</c>).</summary>
internal static class SeqgenVerb
{
    private const string Name = "seqgen";

    private const string Usage =
        "Usage: mlr seqgen [options]\n" +
        "Produces a sequence of counters.  Discards the input record stream. Produces\n" +
        "output as specified by the options.\n" +
        "\n" +
        "Options:\n" +
        "-f {name}       Field name for counters. Default \"i\".\n" +
        "--start {value} Inclusive start value. Default 1.\n" +
        "--step {value}  Step value. Default 1. May be negative but not zero (unless\n" +
        "                start == stop).\n" +
        "--stop {value}  Inclusive stop value. Default 100.\n" +
        "-h|--help       Show this message.\n" +
        "Start, stop, and/or step may be floating-point. Output is integer if start,\n" +
        "stop, and step are all integers. Step may be negative. It may not be zero\n" +
        "unless start == stop.\n";

    private static readonly Dictionary<string, VerbFlagHandler<Settings>> Flags = new(StringComparer.Ordinal)
    {
        ["-f"] = (settings, flag, cursor) => cursor.TakeText(flag, value => settings.FieldName = value),
        ["--start"] = (settings, flag, cursor) => cursor.TakeText(flag, value => settings.Start = value),
        ["--stop"] = (settings, flag, cursor) => cursor.TakeText(flag, value => settings.Stop = value),
        ["--step"] = (settings, flag, cursor) => cursor.TakeText(flag, value => settings.Step = value),
    };

    /// <summary>Gets the verb's catalogue entry.</summary>
    public static VerbEntry Entry { get; } = new(Name, Usage, Parse) { IgnoresInput = true };

    private static VerbParseResult Parse(IReadOnlyList<string> arguments, int verbIndex)
    {
        VerbArgumentCursor cursor = new(Name, arguments, verbIndex);
        Settings settings = new();
        return VerbFlagLoop.Run(cursor, settings, Flags, Usage)
            ?? VerbParseResult.Parsed(cursor.Index, surroundings => Construct(settings, surroundings));
    }

    private static SeqgenTransformer Construct(Settings settings, VerbSurroundings surroundings)
    {
        MillerValue start = Number("start", settings.Start, surroundings);
        MillerValue stop = Number("stop", settings.Stop, surroundings);
        MillerValue step = Number("step", settings.Step, surroundings);
        VerbBuiltInFunction isPastStop = surroundings.FindFunction(PastStopOperator(AsFloat(start), AsFloat(stop), AsFloat(step)), 2);
        return new SeqgenTransformer(settings.FieldName, start, counter => isPastStop(counter, stop).BooleanValue, Adder(surroundings, step));
    }

    private static Func<MillerValue, MillerValue> Adder(VerbSurroundings surroundings, MillerValue step)
    {
        VerbBuiltInFunction add = surroundings.FindFunction("+", 2);
        return counter => add(counter, step);
    }

    private static MillerValue Number(string name, string text, VerbSurroundings surroundings)
    {
        MillerValue value = surroundings.InferType(text);
        return value.IsNumeric ? value : throw new VerbStoppedException($"mlr seqgen: {name} value should be number; got \"{text}\"\n");
    }

    private static double AsFloat(MillerValue number) => number.Kind == MillerValueKind.Int ? number.IntValue : number.FloatValue;

    /// <summary>Gives the comparison with the stop value that ends the counting; with a zero step and equal ends it holds at once, so mlr counts nothing.</summary>
    private static string PastStopOperator(double start, double stop, double step)
    {
        if (step == 0)
        {
            return start == stop ? "==" : throw new VerbStoppedException("mlr seqgen: step must not be zero unless start == stop\n");
        }

        return step > 0 ? ">" : "<";
    }

    private sealed class Settings
    {
        public string FieldName { get; set; } = "i";

        public string Start { get; set; } = "1";

        public string Stop { get; set; } = "100";

        public string Step { get; set; } = "1";
    }
}
