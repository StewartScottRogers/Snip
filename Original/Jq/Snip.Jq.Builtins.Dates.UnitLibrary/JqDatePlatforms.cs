namespace Snip.Jq.Builtins.Dates;

/// <summary>Picks the <see cref="JqDatePlatform"/> for a .NET runtime identifier.</summary>
public static class JqDatePlatforms
{
    /// <summary>Gets the platform whose jq release build a runtime identifier's machine runs.</summary>
    /// <param name="runtimeIdentifier">The runtime identifier, such as <c>win-x64</c>, <c>osx-arm64</c> or <c>linux-musl-x64</c>.</param>
    /// <returns>Windows for <c>win</c>, macOS for <c>osx</c>, and Linux for anything else.</returns>
    public static JqDatePlatform FromRuntimeIdentifier(string runtimeIdentifier)
    {
        ArgumentNullException.ThrowIfNull(runtimeIdentifier);
        return runtimeIdentifier.Split('-')[0] switch
        {
            "win" => JqDatePlatform.Windows,
            "osx" => JqDatePlatform.MacOS,
            _ => JqDatePlatform.Linux,
        };
    }
}
