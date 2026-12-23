using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Output;

/// <summary>
/// Files and commands in memory, as DKVP lines between <c>[</c> and <c>]</c>, one pair for each time a file was opened. A
/// path or command that holds <c>bad</c> cannot be opened, one that holds <c>full</c> does not take every record, and one that
/// holds <c>format</c> has no writer.
/// </summary>
internal sealed class FakeVerbOutputs : IVerbOutputs
{
    public Dictionary<string, string> Files { get; } = new(StringComparer.Ordinal);

    public List<string> Commands { get; } = [];

    public List<string> Folders { get; } = [];

    public int OpenCount { get; private set; }

    public int MostOpen { get; private set; }

    public string FormatName => "dkvp";

    public IVerbRecordOutput OpenFile(string path, bool append)
    {
        if (path.Contains("bad", StringComparison.Ordinal))
        {
            throw new IOException($"open {path}: no such file or directory");
        }

        this.Files[path] = append ? this.Files.GetValueOrDefault(path, string.Empty) : string.Empty;
        return new Output(this, path);
    }

    public IVerbRecordOutput StartCommand(string command)
    {
        this.Commands.Add(command);
        return this.OpenFile("| " + command, append: false);
    }

    public void CreateFolder(string path)
    {
        if (path.Contains("bad", StringComparison.Ordinal))
        {
            throw new IOException($"mkdir {path}: not a directory");
        }

        this.Folders.Add(path);
    }

    /// <summary>Holds the records until it is closed, as a pretty-print writer does.</summary>
    private sealed class Output : IVerbRecordOutput
    {
        private readonly FakeVerbOutputs outputs;
        private readonly string path;
        private readonly List<MillerMap> held = [];

        public Output(FakeVerbOutputs outputs, string path)
        {
            this.outputs = outputs;
            this.path = path;
            outputs.OpenCount++;
            outputs.MostOpen = Math.Max(outputs.MostOpen, outputs.OpenCount);
        }

        public void Write(MillerMap record)
        {
            if (this.path.Contains("format", StringComparison.Ordinal))
            {
                throw new FormatException("output file format \"nosuch\" not found");
            }

            this.held.Add(record);
        }

        public void Close()
        {
            this.outputs.OpenCount--;
            this.outputs.Files[this.path] += "[" + string.Join('|', this.held.Select(Line)) + "]";
            if (this.path.Contains("full", StringComparison.Ordinal))
            {
                throw new IOException($"{this.path} is full");
            }
        }

        private static string Line(MillerMap record) => string.Join(',', record.Select(field => $"{field.Key}={field.Value.OutputText}"));
    }
}
