namespace Snip.Gdu.Report.Json;

/// <summary>A gdu JSON export that is about to be read (<c>-f</c>). As in gdu it is opened first, so that nothing says it is being read when it could not be opened.</summary>
/// <param name="IsOpened">Whether there is an export to read.</param>
/// <param name="Read">Reads it, once: the rebuilt tree, or gdu's message, also the one for a file that could not be opened.</param>
public sealed record JsonAnalysisInput(bool IsOpened, Func<JsonImportOutcome> Read);
