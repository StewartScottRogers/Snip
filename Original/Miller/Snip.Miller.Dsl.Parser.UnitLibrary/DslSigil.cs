namespace Snip.Miller.Dsl.Parser;

/// <summary>The token types one sigil (<c>$</c> for fields, <c>@</c> for out-of-stream variables) starts.</summary>
/// <param name="NameType">The token type of a plain name, such as <c>$x</c>.</param>
/// <param name="BracedType">The token type of a braced name, such as <c>${a b}</c>.</param>
/// <param name="FullType">The token type of the whole map, <c>$*</c> or <c>@*</c>.</param>
/// <param name="IndirectType">The token type of the indirect opener, <c>$[</c> or <c>@[</c>.</param>
/// <param name="AllowsLeadingDigit">Whether a plain name may start with a digit (<c>$1</c> may; <c>@1</c> may not).</param>
internal sealed record DslSigil(string NameType, string BracedType, string FullType, string IndirectType, bool AllowsLeadingDigit)
{
    /// <summary>The field sigil, <c>$</c>.</summary>
    public static readonly DslSigil Field = new("field_name", "braced_field_name", "full_srec", "dollar_lbrack", true);

    /// <summary>The out-of-stream variable sigil, <c>@</c>.</summary>
    public static readonly DslSigil Oosvar = new("oosvar_name", "braced_oosvar_name", "full_oosvar", "at_lbrack", false);

    /// <summary>Whether <paramref name="character"/> may start a plain name after this sigil.</summary>
    public bool StartsName(char character)
    {
        return AllowsLeadingDigit ? DslCharacterClasses.IsNameCharacter(character) : DslCharacterClasses.IsLeadingNameCharacter(character);
    }
}
