namespace Snip.Fzf.Session.Matching;

/// <summary>A search finished and its result list replaced the previous one (fzf's <c>EvtSearchFin</c>).</summary>
/// <param name="Result">The new result list, which is an earlier search's when the matcher still had it.</param>
/// <param name="Request">The search it answers: the very object <see cref="FzfMatcher.Reset"/> was given.</param>
public sealed record FzfResultsChanged(FzfMatchResult Result, FzfMatchRequest Request) : FzfMatcherEvent;
