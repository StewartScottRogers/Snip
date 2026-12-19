namespace Snip.Miller.Dsl.Evaluator.Verbs;

/// <summary>A verb that runs a Miller DSL program: its name, its <c>--help</c> text and its parser.</summary>
/// <param name="Name">The verb's name.</param>
/// <param name="Usage">The verb's <c>--help</c> text.</param>
/// <param name="Parse">The verb's parser.</param>
public sealed record DslVerb(string Name, string Usage, DslVerbParser Parse);
