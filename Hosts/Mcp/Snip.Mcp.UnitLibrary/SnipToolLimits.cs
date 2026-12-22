namespace Snip.Mcp;

/// <summary>What each tool's description says the server refuses (ADR-0187). <c>SideEffectGate</c> does the refusing; this only tells of it.</summary>
internal static class SnipToolLimits
{
    private const string EveryTool =
        "Here it never starts a program and never creates, changes or deletes a file: a call that would is refused, with a message on standard error and a nonzero exit code.";

    private static readonly Dictionary<string, string> RefusedOptions = new(StringComparer.Ordinal)
    {
        ["find"] = "-x/--exec and -X/--exec-batch",
        ["search"] = "--pre, and -z/--search-zip on a compressed file, also when the file RIPGREP_CONFIG_PATH names sets them",
        ["disk"] = "-o/--output-file with a file name (-o - writes to standard output)",
        ["csv"] = "in2csv --write-sheets, and csvsql or sql2csv creating or changing a database file",
        ["data"] = "the DSL functions system and exec, and output redirected to a file or a command (tee, emit, print or dump with >, >> or |)",
    };

    /// <summary>Describes what the server refuses the command.</summary>
    /// <param name="commandName">The command, such as <c>find</c>.</param>
    /// <returns>One or two sentences: what every tool is refused, then the command's own options that need it.</returns>
    public static string Describe(string commandName) =>
        RefusedOptions.TryGetValue(commandName, out string? options) ? $"{EveryTool} That refuses {options}." : EveryTool;
}
