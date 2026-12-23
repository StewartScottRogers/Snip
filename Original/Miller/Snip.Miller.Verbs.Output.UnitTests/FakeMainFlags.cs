namespace Snip.Miller.Verbs.Output;

/// <summary>A main flag table of two flags: <c>--ojson</c>, and <c>-o</c>, which takes a value.</summary>
internal sealed class FakeMainFlags : IVerbMainFlags
{
    public VerbMainFlag Read(IReadOnlyList<string> arguments, int index) => arguments[index] switch
    {
        "--ojson" => new VerbMainFlag(index + 1, null),
        "-o" when index + 1 < arguments.Count => new VerbMainFlag(index + 2, null),
        "-o" => new VerbMainFlag(null, "mlr: option \"-o\" missing argument(s)."),
        _ => new VerbMainFlag(null, null),
    };
}
