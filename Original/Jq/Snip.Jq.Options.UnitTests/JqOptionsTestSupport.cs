using System.Text;
using Snip.Jq.Json.Values;
using Snip.Jq.Json.Writing;

namespace Snip.Jq.Options;

/// <summary>A hand-written <see cref="IJqArgumentFileReader"/> over files held in memory.</summary>
internal sealed class FakeArgumentFileReader : IJqArgumentFileReader
{
    private readonly Dictionary<string, JqArgumentFileContent> files = new(StringComparer.Ordinal);

    public List<string> PathsRead { get; } = [];

    public FakeArgumentFileReader With(string path, string text)
    {
        files[path] = JqArgumentFileContent.FromBytes(Encoding.Latin1.GetBytes(text));
        return this;
    }

    public FakeArgumentFileReader WithOpenFailure(string path, string reason)
    {
        files[path] = JqArgumentFileContent.FromOpenFailure(reason);
        return this;
    }

    public JqArgumentFileContent Read(string path)
    {
        PathsRead.Add(path);
        return files.TryGetValue(path, out JqArgumentFileContent? content)
            ? content
            : JqArgumentFileContent.FromOpenFailure("No such file or directory");
    }
}

/// <summary>Helpers the option tests share.</summary>
internal static class JqOptionsTestSupport
{
    public static JqParseResult Parse(params string[] arguments)
    {
        return JqCommandLineParser.Parse(arguments, new FakeArgumentFileReader());
    }

    public static JqCommandLine ParseRun(params string[] arguments)
    {
        JqParseResult result = Parse(arguments);
        Assert.AreEqual(JqParseOutcome.Run, result.Outcome, Encoding.UTF8.GetString(result.StandardError));
        return result.CommandLine;
    }

    /// <summary>Standard error as text, each byte one character (Latin-1), so a lone UTF-8 byte stays visible.</summary>
    public static string ErrorText(JqParseResult result)
    {
        return Encoding.Latin1.GetString(result.StandardError);
    }

    public static string Compact(JqValue value)
    {
        return JqValueDumper.Dump(value, new JqDumpOptions { Pretty = false });
    }

    /// <summary>A text measured from the pinned binary, embedded in this assembly, with LF line endings.</summary>
    public static string Measured(string name)
    {
        using Stream stream = typeof(JqOptionsTestSupport).Assembly.GetManifestResourceStream("Measured." + name)!;
        using StreamReader reader = new(stream, Encoding.UTF8);
        return reader.ReadToEnd().Replace("\r\n", "\n", StringComparison.Ordinal);
    }
}
