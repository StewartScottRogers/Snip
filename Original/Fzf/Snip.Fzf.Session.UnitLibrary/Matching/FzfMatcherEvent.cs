namespace Snip.Fzf.Session.Matching;

/// <summary>What <see cref="FzfMatcher"/> tells the finder's loop, as fzf 0.76.0's matcher sets <c>EvtSearchFin</c> on its event box.</summary>
public abstract record FzfMatcherEvent;
