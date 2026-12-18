using Snip.Jq.Builtins.Math.Calling;
using Snip.Jq.Builtins.Math.Libm;

namespace Snip.Jq.Builtins.Math.Functions;

/// <summary>
/// jq's <c>modf</c>: the input's fractional and integral parts, as [fraction, integer] (C's <c>modf</c>).
/// </summary>
internal sealed class JqModfBuiltin() : JqPairLibmBuiltin("modf", CFloatingPoint.SplitInteger);
