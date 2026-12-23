namespace Snip.Miller.Verbs.Fields.LetterCase;

/// <summary>What a character does to the words around it when Go's <c>cases</c> package changes letter case.</summary>
[Flags]
internal enum CaseClass
{
    /// <summary>None of the others: a digit, or a letter of a script without case.</summary>
    None = 0,

    /// <summary>A letter that has case.</summary>
    Cased = 1,

    /// <summary>A character the search for the end of a word skips, such as an accent or an apostrophe.</summary>
    CaseIgnorable = 2,

    /// <summary>Punctuation that can stand inside a word, such as <c>'</c> and <c>.</c>; two in a row end the word.</summary>
    MidWord = 4,

    /// <summary>A character that ends a word.</summary>
    Break = 8,
}
