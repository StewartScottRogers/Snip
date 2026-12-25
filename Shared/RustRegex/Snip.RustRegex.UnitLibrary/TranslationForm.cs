namespace Snip.RustRegex;

/// <summary>What a translation leaves for the caller to write otherwise.</summary>
/// <param name="KeepsWordClasses">Whether <c>\w</c> and <c>\W</c> stay as they are, .NET's own.</param>
/// <param name="KeepsWhole">Whether a character past U+FFFF is written as <c>\U0001F600</c>, which .NET does not know, and not as a surrogate pair.</param>
internal readonly record struct TranslationForm(bool KeepsWordClasses = false, bool KeepsWhole = false)
{
    /// <summary>Whether an escape becomes a class with the word characters of the regex crate.</summary>
    /// <param name="letter">The letter after the backslash.</param>
    public bool WritesWord(char letter) => !KeepsWordClasses && (letter is 'w' or 'W');
}
