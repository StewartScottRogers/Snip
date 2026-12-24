namespace Snip.Ripgrep.Logging;

/// <summary>Writes the log lines a test expects, with the platform's separators as rg 16.0.0 has them.</summary>
internal static class LogLines
{
    /// <summary>A line of <c>crates/ignore/src/walk.rs</c>.</summary>
    public static string Walk(int line, string message) => Of("DEBUG", "ignore::walk", "crates/ignore/src/walk.rs", line, message);

    /// <summary>An entry that a rule skips; <paramref name="path"/> is written with <c>/</c>.</summary>
    public static string Ignoring(string path, string match) => Walk(2145, $"ignoring {Shown(path)}: Ignore(IgnoreMatch({match}))");

    /// <summary>An entry that a rule keeps.</summary>
    public static string Whitelisting(string path, string match) => Walk(2148, $"whitelisting {Shown(path)}: Whitelist(IgnoreMatch({match}))");

    /// <summary>A line of an ignore file named with <c>/</c>.</summary>
    public static string Gitignore(string file, string original, string actual, bool isWhitelist = false, bool isOnlyDirectory = false) =>
        $"Gitignore(Glob {{ from: Some(\"{Shown(file).Replace("\\", "\\\\", StringComparison.Ordinal)}\"), original: \"{original}\", actual: \"{actual}\", "
        + $"is_whitelist: {(isWhitelist ? "true" : "false")}, is_only_dir: {(isOnlyDirectory ? "true" : "false")} }})";

    /// <summary>An ignore file that was read.</summary>
    public static string Opened(string file) => Of("DEBUG", "ignore::gitignore", "crates/ignore/src/gitignore.rs", 460, "opened gitignore file: " + Shown(file));

    /// <summary>A line of <c>crates/core/flags/hiargs.rs</c>.</summary>
    public static string Resolving(int line, string message, string level = "DEBUG") => Of(level, "rg::flags::hiargs", "crates/core/flags/hiargs.rs", line, message);

    /// <summary>Any line.</summary>
    public static string Of(string level, string target, string file, int line, string message) => $"rg: {level}|{target}|{RipgrepFixture.Native(file)}:{line}: {message}\n";

    // rg shows a path it walked as "./" and then the platform's separators, and never changes the slash of "info/exclude".
    private static string Shown(string path) => path.StartsWith("./", StringComparison.Ordinal)
        ? "./" + RipgrepFixture.Native(path[2..]).Replace(RipgrepFixture.Native("info/exclude"), "info/exclude", StringComparison.Ordinal)
        : path;
}
