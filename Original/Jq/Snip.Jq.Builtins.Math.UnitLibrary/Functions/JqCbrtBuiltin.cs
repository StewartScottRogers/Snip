using Snip.Jq.Builtins.Math.Calling;

namespace Snip.Jq.Builtins.Math.Functions;

/// <summary>
/// jq's <c>cbrt</c>: the cube root of the input (C's <c>cbrt</c>).
/// </summary>
internal sealed class JqCbrtBuiltin() : JqUnaryLibmBuiltin("cbrt", double.Cbrt);
