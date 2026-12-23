namespace Snip.Miller.Verbs.Output;

/// <summary>What reading one main flag among a verb's own gave. Both are <see langword="null"/> when no main flag has the name.</summary>
/// <param name="NextArgumentIndex">For a flag taken, the index just after it and its values.</param>
/// <param name="ErrorText">For a main flag used wrongly, mlr's whole message without its final newline.</param>
public sealed record VerbMainFlag(int? NextArgumentIndex, string? ErrorText);
