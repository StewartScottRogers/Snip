namespace Snip.Diff;

/// <summary>Ends a run with exit code 2. Its message is what goes to standard error, newlines included.</summary>
internal sealed class DiffTroubleException(string message) : Exception(message);
