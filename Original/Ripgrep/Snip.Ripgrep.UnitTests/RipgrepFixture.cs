using System.Text;
using Snip.Command.Abstractions;

namespace Snip.Ripgrep;

/// <summary>
/// The tree that Documentation/Product/Upstreams/Ripgrep.md's measurements were made on, in a temporary directory of
/// its own, and a machine whose working directory it is. Expected texts were measured on rg 16.0.0 over the same tree.
/// </summary>
internal sealed class RipgrepFixture : IDisposable
{
    public RipgrepFixture()
    {
        Root = Path.Join(Path.GetTempPath(), "snip-rg-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Join(Root, ".git"));
        Write(".gitignore", "ignored/\n");
        Write(".hid.rs", "hello rs\n");
        Write(".hidden/s.rs", "secret hello\n");
        Write("bin.dat", "hel\0lo\n");
        Write("docs/readme.md", "# Readme\nHello world\nhello again hello\n");
        Write("ignored/skip.rs", "hello skip\n");
        Write("src/main.rs", "fn main() {\n    println!(\"hello\");\n}\n");
        Write("src/sub/deep.txt", "hello\n");
        Environment = RipgrepEnvironment.ForThisMachine() with
        {
            WorkingDirectory = Root,
            ReadVariable = name => Variables.GetValueOrDefault(name),
            ProcessorCount = 4,
            OutputIsTerminal = _ => false,
            InputIsReadable = invocation => invocation.Input.Peek() >= 0,
            FindOutputFile = _ => null,
            FindAccountHome = () => null,
        };
    }

    /// <summary>The text of Rust's error for a file that is not there.</summary>
    public static string NotFound { get; } = OperatingSystem.IsWindows()
        ? "The system cannot find the file specified. (os error 2)"
        : "No such file or directory (os error 2)";

    public string Root { get; }

    /// <summary>
    /// <see cref="Root" /> with every link followed, as rg names the files above a search path. The temporary directory may sit behind a
    /// link: macOS's <c>/var</c> is <c>/private/var</c>.
    /// </summary>
    public string RealRoot => FollowLinks(Root);

    public Dictionary<string, string> Variables { get; } = [];

    public RipgrepEnvironment Environment { get; set; }

    /// <summary>Turns <c>/</c> into the platform's separator, as rg prints the paths it walks.</summary>
    public static string Native(string text) => text.Replace('/', Path.DirectorySeparatorChar);

    public string Write(string path, string contents) => Write(path, Encoding.Latin1.GetBytes(contents));

    public string Write(string path, byte[] contents)
    {
        string full = Path.Join(Root, path);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllBytes(full, contents);
        return full;
    }

    /// <summary>Runs a command line whose arguments are separated by spaces.</summary>
    public RunResult Run(string arguments) => Run(arguments.Split(' '));

    public RunResult Run(string[] arguments, string input = "")
    {
        using StringWriter output = new();
        using StringWriter error = new();
        using StringReader reader = new(input);
        int exitCode = new RipgrepCommand(() => Environment).Run(new SnipInvocation(arguments, reader, output, error, CancellationToken.None));
        return new RunResult(exitCode, output.ToString(), error.ToString());
    }

    public void Dispose() => Directory.Delete(Root, recursive: true);

    private static string FollowLinks(string path)
    {
        string? parent = Path.GetDirectoryName(path);
        if (parent is null)
        {
            return path;
        }

        string followed = Path.Join(FollowLinks(parent), Path.GetFileName(path));
        string? target = Directory.ResolveLinkTarget(followed, returnFinalTarget: true)?.FullName;
        return target is null ? followed : FollowLinks(target);
    }
}

/// <summary>What one run answered.</summary>
internal sealed record RunResult(int ExitCode, string Output, string Error)
{
    /// <summary>The output's lines in ordinal order, for runs whose files come in any order.</summary>
    public string SortedOutput => string.Join('\n', Output.TrimEnd('\n').Split('\n').Order(StringComparer.Ordinal));
}
