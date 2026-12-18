using System.Numerics;

namespace Snip.Csvkit.In2csv.Fixed;

/// <summary>csvkit's <c>FixedWidthField</c> namedtuple (<c>csvkit/convert/fixed.py</c> line 96): a column's name, zero-based start and length.</summary>
/// <param name="Name">The column's name.</param>
/// <param name="Start">The zero-based start, in code points.</param>
/// <param name="Length">The length, in code points.</param>
internal sealed record FixedWidthField(object? Name, BigInteger Start, BigInteger Length);
