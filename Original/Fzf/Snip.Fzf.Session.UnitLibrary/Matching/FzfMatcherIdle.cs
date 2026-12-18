namespace Snip.Fzf.Session.Matching;

/// <summary>The matcher has no search running or waiting: the last <see cref="FzfResultsChanged"/> is up to date.</summary>
public sealed record FzfMatcherIdle : FzfMatcherEvent;
