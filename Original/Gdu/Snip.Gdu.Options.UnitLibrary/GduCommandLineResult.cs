namespace Snip.Gdu.Options;

/// <summary>The outcome of parsing gdu's config files and command line.</summary>
/// <param name="Options">The options, or null when the command line has an error.</param>
/// <param name="Error">pflag's error message (printed by gdu as <c>Error: &lt;message&gt;</c>, exit 1), or null.</param>
/// <param name="ConfigMessages">
/// The whole stderr lines gdu prints about its config files once the command line parsed
/// (<c>gdu: ignoring the config file: ...</c>, <c>gdu: x.yaml: ignoring unknown settings: ...</c>).
/// </param>
public sealed record GduCommandLineResult(GduOptions? Options, string? Error, IReadOnlyList<string> ConfigMessages);
