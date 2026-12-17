namespace Snip.Jq.Json.Reading;

/// <summary>jv_parse.c's <c>chclass</c>: how the scanner treats a byte outside a string.</summary>
internal enum JqCharacterClass
{
    Literal,
    Whitespace,
    Structure,
    Quote,
}
