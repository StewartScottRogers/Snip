namespace Snip.Fzf.Session.Matching;

/// <summary>A search finished and its result list replaced the previous one (fzf's <c>EvtSearchFin</c>).</summary>
/// <param name="Result">The new result list.</param>
public sealed record FzfResultsChanged(FzfMatchResult Result) : FzfMatcherEvent;
