using Snip.Jq.Evaluator.Engine;

namespace Snip.Jq.Evaluator.Paths;

/// <summary>One way a pattern binds in path mode: the scope with its variables, and the path its destructuring left.</summary>
/// <param name="Scope">The scope with the pattern's variables bound.</param>
/// <param name="Tracked">The last value destructuring reached, with its tracked path.</param>
internal readonly record struct JqTrackedBinding(JqScope Scope, JqTrackedValue Tracked);
