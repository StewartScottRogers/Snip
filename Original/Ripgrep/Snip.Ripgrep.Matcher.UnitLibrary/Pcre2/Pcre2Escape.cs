namespace Snip.Ripgrep.Matcher.Pcre2;

/// <summary>What a backslash and what follows it means.</summary>
/// <param name="Letter">The character after the backslash.</param>
/// <param name="CodePoint">The character it stands for; null when it stands for no single one.</param>
/// <param name="Characters">The class it stands for; null when it stands for none.</param>
internal readonly record struct Pcre2Escape(char Letter, int? CodePoint, CharacterClass? Characters);
