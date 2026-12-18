namespace Snip.Miller.Verbs.Join;

/// <summary>
/// A stand-in for Miller's main flag table: <c>--icsv</c> and <c>-n</c> take no argument,
/// <c>-i</c>, <c>--ifs</c> and <c>--from</c> take one (with mlr's message when it is missing),
/// and <c>-i</c> names only dkvp, csv or json, else <see cref="CheckFlags"/> gives mlr's message.
/// </summary>
internal sealed class FakeLeftFileFormat : IJoinLeftFileFormat
{
    private static readonly Dictionary<string, int> ArgumentCounts = new(StringComparer.Ordinal)
    {
        ["--icsv"] = 0,
        ["-n"] = 0,
        ["-i"] = 1,
        ["--ifs"] = 1,
        ["--from"] = 1,
    };

    public List<IReadOnlyList<string>> CheckedFlags { get; } = [];

    public JoinLeftFileFlag TakeFlag(IReadOnlyList<string> arguments, int index)
    {
        if (!ArgumentCounts.TryGetValue(arguments[index], out int count))
        {
            return JoinLeftFileFlag.NotAMainFlag(index);
        }

        return index + count < arguments.Count
            ? JoinLeftFileFlag.Taken(index + 1 + count)
            : JoinLeftFileFlag.Failed($"mlr: option \"{arguments[index]}\" missing argument(s).\nPlease run \"mlr --help\" for detailed usage information.");
    }

    public string? CheckFlags(IReadOnlyList<string> leftFileFormatFlags)
    {
        this.CheckedFlags.Add(leftFileFormatFlags);
        for (int i = 0; i < leftFileFormatFlags.Count - 1; i++)
        {
            if (leftFileFormatFlags[i] == "-i" && leftFileFormatFlags[i + 1] is not ("dkvp" or "csv" or "json"))
            {
                return $"unrecognized input format \"{leftFileFormatFlags[i + 1]}\"";
            }
        }

        return null;
    }
}
