namespace Snip.Gdu.Options;

/// <summary>What reading gdu's config files gave.</summary>
/// <param name="Options">The options they set.</param>
/// <param name="Baseline">The options before the user's file: the defaults and the system file.</param>
/// <param name="UserFile">The user's file as read, or null when there is none or it was ignored.</param>
/// <param name="Errors">Why files were ignored, each the lines of <c>path: reason</c>.</param>
/// <param name="Warnings">What was ignored in the files that were applied.</param>
internal sealed record GduConfigLoad(
    GduOptions Options,
    GduOptions Baseline,
    GduYamlNode? UserFile,
    IReadOnlyList<IReadOnlyList<string>> Errors,
    IReadOnlyList<string> Warnings);
