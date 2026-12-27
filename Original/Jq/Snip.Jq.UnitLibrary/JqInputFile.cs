namespace Snip.Jq;

/// <summary>An input file that was opened, or why it could not be.</summary>
/// <param name="Content">The file, to be read as it is wanted and closed by the caller; <see langword="null"/> when it could not be opened.</param>
/// <param name="OpenFailure">Why it could not be opened, as jq words it; <see langword="null"/> when it was.</param>
internal readonly record struct JqInputFile(Stream? Content, string? OpenFailure);
