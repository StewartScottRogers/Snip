using SystemConsole = System.Console;

namespace Snip.Conformance.Gdu;

/// <summary>
/// The shell the Windows tests give gdu and <c>snip disk</c> for the b key: this test project's own executable, which starts nothing.
/// It writes a prompt, reads one line from the console and writes down its arguments, directory, streams and that line.
/// </summary>
internal static class StandInShell
{
    /// <summary>The environment variable that names the file to write.</summary>
    public const string RecordVariable = "SNIP_STAND_IN_SHELL_RECORD";

    /// <summary>What it writes on the console before it reads.</summary>
    public const string Prompt = "stand-in shell waits";

    /// <summary>Gets the executable's absolute path.</summary>
    public static string ExecutablePath => Path.Combine(AppContext.BaseDirectory, typeof(StandInShell).Assembly.GetName().Name + ".exe");

    /// <summary>Gives the record for a shell that has the terminal as its three streams.</summary>
    /// <param name="directory">Its directory.</param>
    /// <param name="typed">The line it reads.</param>
    /// <param name="arguments">Its arguments.</param>
    /// <returns>The record.</returns>
    public static string RecordOf(string directory, string? typed, params string[] arguments) => RecordOf(directory, typed, "console, console, console", arguments);

    private static int Main(string[] arguments)
    {
        if (Environment.GetEnvironmentVariable(RecordVariable) is not string path)
        {
            SystemConsole.Error.WriteLine($"This stands in for a shell in the tests: {RecordVariable} has to name a file.");
            return 2;
        }

        SystemConsole.Out.WriteLine(Prompt);
        string streams = $"{NameOf(SystemConsole.IsInputRedirected)}, {NameOf(SystemConsole.IsOutputRedirected)}, {NameOf(SystemConsole.IsErrorRedirected)}";
        File.WriteAllText(path, RecordOf(Environment.CurrentDirectory, SystemConsole.In.ReadLine(), streams, arguments));
        return 0;
    }

    private static string NameOf(bool isRedirected) => isRedirected ? "redirected" : "console";

    private static string RecordOf(string directory, string? typed, string streams, string[] arguments) =>
        $"{arguments.Length} arguments: {string.Join('|', arguments)}\ndirectory: {directory}\nstreams: {streams}\ntyped: {typed}\n";
}
