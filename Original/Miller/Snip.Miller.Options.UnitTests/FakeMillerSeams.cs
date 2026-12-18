namespace Snip.Miller.Options;

/// <summary>A hand-written fake of the parser's seams: a dictionary environment, a dictionary file system, and a few verbs.</summary>
internal sealed class FakeMillerSeams
{
    public Dictionary<string, string> Environment { get; } = new(StringComparer.Ordinal);

    public Dictionary<string, string> Files { get; } = new(StringComparer.Ordinal);

    public List<string> FilesRead { get; } = [];

    public MillerOptionSeams Seams => new(
        name => Environment.TryGetValue(name, out string? value) ? value : null,
        ReadFile,
        ScanVerb);

    public MillerFileRead ReadFile(string path)
    {
        FilesRead.Add(path);
        return Files.TryGetValue(path, out string? contents)
            ? MillerFileRead.Success(contents)
            : MillerFileRead.Failure($"open {path}: no such file or directory");
    }

    /// <summary>
    /// cat, sort and head take dash flags (head's -n takes a value), put and filter take dash
    /// flags then one expression, seqgen reads no input; helpme exits 0 and bad fails. Like
    /// every Miller verb, each stops its flags at a "--" and leaves it for the main flags.
    /// </summary>
    private static MillerVerbScan ScanVerb(string verb, IReadOnlyList<string> arguments, int verbIndex)
    {
        int index = verbIndex + 1;
        switch (verb)
        {
            case "cat" or "sort" or "head" or "seqgen":
                index = SkipFlags(arguments, index);
                return MillerVerbScan.Consumed(index, verb == "seqgen");
            case "put" or "filter":
                index = SkipFlags(arguments, index);
                return MillerVerbScan.Consumed(index + 1);
            case "helpme":
                return MillerVerbScan.Exited(0);
            case "bad":
                return MillerVerbScan.Failed("mlr bad: option \"-q\" not recognized");
            default:
                return MillerVerbScan.NotFound();
        }
    }

    private static int SkipFlags(IReadOnlyList<string> arguments, int index)
    {
        while (index < arguments.Count && arguments[index].StartsWith('-') && arguments[index] != "--")
        {
            index += arguments[index] == "-n" ? 2 : 1;
        }

        return index;
    }
}
