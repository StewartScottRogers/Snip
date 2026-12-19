namespace Snip.Bat;

/// <summary>A bat feature <c>snip view</c> does not do yet: exit code 2 and <c>snip view: ... is not yet ported from bat.</c>
/// on standard error, so nothing is described as working before it does.</summary>
/// <param name="feature">The feature as the user asked for it, such as <c>colour output (-f, --color=always)</c>.</param>
internal sealed class BatNotYetPortedException(string feature) : Exception($"snip view: {feature} is not yet ported from bat.\n")
{
    /// <summary>The exit code: a usage error.</summary>
    public const int ExitCode = 2;
}
