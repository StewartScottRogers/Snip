using Snip.Jq.Builtins.Math.Calling;

namespace Snip.Jq.Builtins.Math.Functions;

/// <summary>
/// jq's <c>gamma</c>: C's <c>gamma</c> of the input, which is <c>lgamma</c> in glibc and <c>tgamma</c> in jq's macOS
/// build.
/// </summary>
/// <param name="function">The platform's <c>gamma</c>.</param>
internal sealed class JqGammaBuiltin(Func<double, double> function) : JqUnaryLibmBuiltin("gamma", function);
