namespace Snip.Bat.Pager;

/// <summary>Pagers that start no process: each start is recorded, and what a pager is given comes out between <c>&lt;</c> and <c>&gt;</c>.</summary>
internal sealed class FakePagerProcesses : IPagerProcesses
{
    /// <summary>The paths that name a program.</summary>
    public HashSet<string> Programs { get; } = new(StringComparer.Ordinal) { "/bin/less", "/bin/more", "/bin/other" };

    /// <summary>The command lines started, <c>LESSCHARSET</c> first when it is set, each argument in brackets.</summary>
    public List<string> Started { get; } = [];

    /// <summary>The programs asked for their version.</summary>
    public List<string> AskedForVersion { get; } = [];

    public PagerVersionAnswer? Version { get; set; } = new(0, "less 710 (PCRE2 regular expressions)\n", string.Empty);

    /// <summary>Whether starting a program fails.</summary>
    public bool FailsToStart { get; init; }

    /// <summary>Whether the pager quits before it reads anything.</summary>
    public bool QuitsAtOnce { get; init; }

    public bool OutputIsTerminal { get; init; }

    public int Ended { get; private set; }

    public bool IsProgram(string path) => Programs.Contains(path);

    public bool IsTerminal(TextWriter output) => OutputIsTerminal;

    public PagerVersionAnswer? AskVersion(string programName, string programPath)
    {
        AskedForVersion.Add(programPath);
        return Version;
    }

    public IPagerProcess? Start(PagerCommandLine commandLine, TextWriter output, TextWriter error, CancellationToken cancellation)
    {
        if (FailsToStart)
        {
            return null;
        }

        string charset = commandLine.SetsLessCharset ? "LESSCHARSET=UTF-8 " : string.Empty;
        Started.Add(charset + commandLine.ProgramPath + string.Concat(commandLine.Arguments.Select(argument => $" [{argument}]")));
        return new FakePagerProcess(this, output);
    }

    private sealed class FakePagerProcess(FakePagerProcesses owner, TextWriter output) : IPagerProcess
    {
        private readonly StringWriter given = new();

        public TextWriter Input => owner.QuitsAtOnce ? new ClosedPipeWriter() : given;

        public void Dispose()
        {
            output.Write("<" + given + ">");
            owner.Ended++;
        }
    }

    private sealed class ClosedPipeWriter : StringWriter
    {
        public override void Write(char value) => throw new IOException("The pipe is being closed.");

        public override void Write(string? value) => throw new IOException("The pipe is being closed.");
    }
}
