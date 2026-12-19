using Snip.Jq.Builtins.Math.Calling;

namespace Snip.Jq.Builtins.Math.Functions;

/// <summary>
/// jq's <c>sinh</c>: the hyperbolic sine of the input (C's <c>sinh</c>).
/// </summary>
internal sealed class JqSinhBuiltin() : JqUnaryLibmBuiltin("sinh", double.Sinh);
