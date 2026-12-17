using Snip.Ripgrep.Options.Flags;

namespace Snip.Ripgrep.Options.UnitTests.Flags;

/// <summary>A config file seam over an in-memory file table; a path not in the table fails with Windows' text.</summary>
internal sealed class FakeRipgrepConfigFileReader(IReadOnlyDictionary<string, string> files) : IRipgrepConfigFileReader
{
    public const string MissingFileError = "The system cannot find the file specified. (os error 2)";

    public List<string> ReadPaths { get; } = [];

    public static FakeRipgrepConfigFileReader Empty { get; } = new(new Dictionary<string, string>());

    public bool TryReadAllText(string path, out string contents, out string errorText)
    {
        ReadPaths.Add(path);
        bool found = files.TryGetValue(path, out string? text);
        contents = text ?? string.Empty;
        errorText = found ? string.Empty : MissingFileError;
        return found;
    }
}
