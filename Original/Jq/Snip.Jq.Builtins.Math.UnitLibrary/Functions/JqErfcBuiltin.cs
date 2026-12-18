using Snip.Jq.Builtins.Math.Calling;
using Snip.Jq.Builtins.Math.Libm;

namespace Snip.Jq.Builtins.Math.Functions;

/// <summary>
/// jq's <c>erfc</c>: the complementary error function of the input (C's <c>erfc</c>).
/// </summary>
internal sealed class JqErfcBuiltin() : JqUnaryLibmBuiltin("erfc", CMathLibrary.Current.Erfc);
