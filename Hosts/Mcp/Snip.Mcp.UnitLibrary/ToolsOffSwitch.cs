namespace Snip.Mcp;

/// <summary>
/// The one file outside the host that turns all of Oh Really Media's tools off (Standards/Compatibility.md, point 3):
/// <c>darkfactory/tools-off</c> under <c>LOCALAPPDATA</c>, or under <c>~/.local/share</c> without it.
/// </summary>
/// <param name="variable">Reads an environment variable.</param>
/// <param name="homeFolder">The user's home folder.</param>
/// <param name="exists">Tells whether a file is there.</param>
public sealed class ToolsOffSwitch(Func<string, string?> variable, string homeFolder, Func<string, bool> exists)
{
    /// <summary>Gets where the file is looked for.</summary>
    public string FilePath { get; } = Path.Combine(
        variable("LOCALAPPDATA") is { Length: > 0 } local ? local : Path.Combine(homeFolder, ".local", "share"),
        "darkfactory",
        "tools-off");

    /// <summary>Gets whether the file is there now.</summary>
    public bool IsOff => exists(FilePath);
}
