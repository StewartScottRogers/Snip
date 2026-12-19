using Snip.Jq.Builtins.Math.Calling;

namespace Snip.Jq.Builtins.Math.Functions;

/// <summary>
/// jq's <c>pow</c>: the first argument to the power of the second (C's <c>pow</c>).
/// </summary>
internal sealed class JqPowBuiltin() : JqBinaryLibmBuiltin("pow", double.Pow);
