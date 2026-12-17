namespace Snip.Jq.Json.Reading;

/// <summary>How jq turns its input bytes into input values.</summary>
/// <param name="RawInput"><c>-R</c>: each line is a string, not JSON text.</param>
/// <param name="Slurp"><c>-s</c>: everything read becomes one value, an array of the values (or with <c>-R</c> one string).</param>
/// <param name="ParserOptions">How JSON text is read when <paramref name="RawInput"/> is off.</param>
public sealed record JqInputOptions(bool RawInput, bool Slurp, JqParserOptions ParserOptions);
