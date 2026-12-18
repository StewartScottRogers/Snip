using Snip.Jq.Builtins.Math.Calling;
using Snip.Jq.Builtins.Math.Libm;

namespace Snip.Jq.Builtins.Math.Functions;

/// <summary>
/// jq's <c>fmax</c>: the larger argument, ignoring one that is not a number (C's <c>fmax</c>).
/// </summary>
internal sealed class JqFmaxBuiltin() : JqBinaryLibmBuiltin("fmax", CFloatingPoint.Maximum);
