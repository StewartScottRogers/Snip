using Snip.Jq.Builtins.Math.Calling;

namespace Snip.Jq.Builtins.Math.Functions;

/// <summary>
/// jq's <c>trunc</c>: the input with its fraction dropped (C's <c>trunc</c>).
/// </summary>
internal sealed class JqTruncBuiltin() : JqUnaryLibmBuiltin("trunc", double.Truncate);
