namespace Snip.Conformance.Diff;

/// <summary>The files a case runs on, what standard input holds and the locale.</summary>
/// <param name="Fixture">The files.</param>
/// <param name="StandardInput">What both programs read from standard input.</param>
/// <param name="Locale">The value of <c>LC_ALL</c>.</param>
public sealed record DiffRunCase(FixtureTreeBuilder Fixture, string StandardInput = "", string Locale = "C");
