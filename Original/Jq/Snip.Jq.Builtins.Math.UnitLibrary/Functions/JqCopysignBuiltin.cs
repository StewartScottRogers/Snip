using Snip.Jq.Builtins.Math.Calling;

namespace Snip.Jq.Builtins.Math.Functions;

/// <summary>
/// jq's <c>copysign</c>: the first argument's magnitude with the second's sign (C's <c>copysign</c>).
/// </summary>
internal sealed class JqCopysignBuiltin() : JqBinaryLibmBuiltin("copysign", double.CopySign);
