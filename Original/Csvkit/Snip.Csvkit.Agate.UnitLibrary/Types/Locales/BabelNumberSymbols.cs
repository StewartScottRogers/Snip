namespace Snip.Csvkit.Agate.Types.Locales;

/// <summary>
/// The two symbols of <c>Locale.number_symbols['latn']</c> agate's <c>Number</c> reads (<c>number.py</c>,
/// lines 49-52), after Babel's inheritance from the locale's parents up to <c>root</c>.
/// </summary>
/// <param name="Group">The group symbol (<c>number_symbols['latn']['group']</c>), such as <c>.</c> for <c>de</c>.</param>
/// <param name="Decimal">The decimal symbol (<c>number_symbols['latn']['decimal']</c>), such as <c>,</c> for <c>de</c>.</param>
public sealed record BabelNumberSymbols(string Group, string Decimal);
