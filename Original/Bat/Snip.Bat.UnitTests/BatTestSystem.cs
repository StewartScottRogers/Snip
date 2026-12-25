using System.Text;
using Snip.Bat.ColourSchemes;
using Snip.Bat.Decorations.Changes;
using Snip.Bat.Diagnostics;
using Snip.Bat.Pager;
using Snip.Bat.Syntax.Selection.Mapping;
using Snip.Bat.UserFiles;
using Snip.Bat.Wildcards;
using Snip.Command.Abstractions;

namespace Snip.Bat;

/// <summary>Runs <c>snip view</c> over an in-memory environment: files, variables, Git changes and standard input.</summary>
internal sealed class BatTestSystem
{
    /// <summary>The fixtures of Bat.md's measurements: <c>a.txt</c> is <c>a\nb\n</c>, <c>s.txt</c> is
    /// <c>a\n\n\n\nb\tc\n</c>, <c>b.bin</c> is <c>x\0y</c>, <c>e.txt</c> is empty and <c>q.txt</c> is <c>q</c>.</summary>
    public Dictionary<string, byte[]> Files { get; } = new(StringComparer.Ordinal)
    {
        ["a.txt"] = "a\nb\n"u8.ToArray(),
        ["s.txt"] = "a\n\n\n\nb\tc\n"u8.ToArray(),
        ["b.bin"] = "x\0y"u8.ToArray(),
        ["e.txt"] = [],
        ["q.txt"] = "q"u8.ToArray(),
        ["long.txt"] = "one two three four five six seven\n"u8.ToArray(),
    };

    public Dictionary<string, string> Variables { get; } = new(StringComparer.Ordinal);

    /// <summary>The config files options come from, by path.</summary>
    public Dictionary<string, string> TextFiles { get; } = new(StringComparer.Ordinal);

    /// <summary>The canonical path of each path that is a link.</summary>
    public Dictionary<string, string> Links { get; } = new(StringComparer.Ordinal);

    public Dictionary<string, IReadOnlyDictionary<int, LineChange>> Changes { get; } = new(StringComparer.Ordinal);

    /// <summary>The config file and the cache directory, for what reads or changes them other than the options.</summary>
    public FakeBatUserFiles UserFiles { get; } = new();

    /// <summary>Used in place of <see cref="UserFiles"/> when set, by a test with a temporary directory.</summary>
    public IBatUserFiles? UserFilesOnDisk { get; init; }

    /// <summary>A made-up machine.</summary>
    public BatPlatform Platform { get; init; } = new("Example OS 1", "1.2.3", ["Runtime: Example 10", "Endian: little"]);

    /// <summary>The pagers: less, more and other, which start no process.</summary>
    public FakePagerProcesses Pagers { get; init; } = new();

    /// <summary>The terminal, which answers nothing by default.</summary>
    public FakeBatTerminal Terminal { get; init; } = new();

    public bool Windows { get; init; }

    /// <summary>The operating system whose builtin mapping rules apply: Windows, where most of the pinned outputs were measured.</summary>
    public MappingPlatform MappingPlatform { get; init; } = MappingPlatform.Windows;

    public string StandardInput { get; init; } = string.Empty;

    public static string CurrentDirectory => Path.GetFullPath("work");

    public BatSystem ToSystem() => new(
        name => Variables.GetValueOrDefault(name),
        path => TextFiles.GetValueOrDefault(path),
        path => Links.GetValueOrDefault(path, path),
        new FakeBatFiles(Files),
        UserFilesOnDisk ?? UserFiles,
        path => Changes.GetValueOrDefault(Path.GetFileName(path)),
        Pagers,
        Terminal,
        Terminal.Clock,
        () => Platform,
        () => CurrentDirectory,
        Windows,
        MappingPlatform,
        _ => false,
        () => throw new InvalidOperationException("Only the executable has a command line."),
        new FakeWildcardFiles(),
        "/config/bat",
        "/cache/bat");

    public BatRunResult Run(params string[] arguments)
    {
        using StringWriter output = new();
        using StringWriter error = new();
        using StringReader input = new(StandardInput);
        int exitCode = new BatCommand(ToSystem()).Run(new SnipInvocation(arguments, input, output, error, CancellationToken.None));
        return new BatRunResult(exitCode, output.ToString(), error.ToString());
    }

    /// <summary>Runs over byte streams, as the console does with redirected ones. The writer holds text back until it is flushed.</summary>
    /// <param name="standardInput">The bytes of standard input.</param>
    /// <param name="arguments">The arguments.</param>
    /// <returns>The exit code and the bytes of standard output.</returns>
    public (int ExitCode, byte[] Output) RunOverBytes(byte[] standardInput, params string[] arguments)
    {
        using MemoryStream bytes = new();
        using StreamWriter output = new(bytes, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        using StreamReader input = new(new MemoryStream(standardInput));
        int exitCode = new BatCommand(ToSystem()).Run(new SnipInvocation(arguments, input, output, TextWriter.Null, CancellationToken.None));
        output.Flush();
        return (exitCode, bytes.ToArray());
    }

    private sealed class FakeBatFiles(Dictionary<string, byte[]> files) : IBatFiles
    {
        public BatFileContents Read(string path) => files.TryGetValue(path, out byte[]? bytes)
            ? new BatFileContents(bytes, null)
            : new BatFileContents(null, $"'{path}': No such file or directory (os error 2)");

        public long? Size(string path) => files.TryGetValue(path, out byte[]? bytes) ? bytes.Length : null;

        public bool Exists(string path) => files.ContainsKey(path);
    }
}

/// <summary>What one run of <c>snip view</c> gave.</summary>
/// <param name="ExitCode">The exit code.</param>
/// <param name="Output">Standard output.</param>
/// <param name="Error">Standard error.</param>
internal sealed record BatRunResult(int ExitCode, string Output, string Error)
{
    public const string ErrorPrefix = "\u001b[31m[bat error]\u001b[0m: ";

    public const string WarningPrefix = "\u001b[33m[bat warning]\u001b[0m: ";

    /// <summary>A horizontal grid line: <paramref name="panel"/> lines, the corner, then lines to the width.</summary>
    public static string GridLine(int panel, char corner, int width) =>
        new StringBuilder().Insert(0, "─", panel).Append(corner).Insert(panel + 1, "─", width - panel - 1).Append('\n').ToString();

    /// <summary>A rule across the whole width.</summary>
    public static string Rule(int width) => new StringBuilder().Insert(0, "─", width).Append('\n').ToString();
}
