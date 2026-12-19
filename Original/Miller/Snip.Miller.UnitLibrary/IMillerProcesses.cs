using Snip.Miller.Dsl.Evaluator;
using Snip.Miller.Dsl.Functions;

namespace Snip.Miller;

/// <summary>The commands the DSL runs: <c>system</c> and <c>exec</c>, <c>hostname</c> and <c>os</c>, and <c>| command</c> redirects.</summary>
internal interface IMillerProcesses : IMillerSystemRunner, IDslOutputPipes
{
}
