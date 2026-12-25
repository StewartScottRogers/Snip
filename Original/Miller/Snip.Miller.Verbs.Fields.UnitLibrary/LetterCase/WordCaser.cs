using System.Text;

namespace Snip.Miller.Verbs.Fields.LetterCase;

/// <summary>
/// Changes a text's letter case as mlr 6.24.0's <c>case</c> verb does. Upper, lower and title case follow the
/// <c>cases</c> package of golang.org/x/text v0.44.0 for no particular language (BSD-3-Clause, Copyright 2009 The Go
/// Authors); sentence case is Miller's own.
/// </summary>
internal sealed class WordCaser
{
    // How many characters Go looks past a capital sigma for the letter that says whether the word goes on.
    private const int LongestLookahead = 31;

    private static readonly Rune CapitalSigma = new('\u03A3');

    private readonly Rune[] characters;
    private readonly StringBuilder output;
    private int position;
    private bool isInsideWord;

    private WordCaser(string text)
    {
        this.characters = [.. text.EnumerateRunes()];
        this.output = new StringBuilder(text.Length);
    }

    /// <summary>Gives the text in upper case.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The text in upper case.</returns>
    public static string ToUpper(string text) => WithBytesOf(text, string.Concat(text.EnumerateRunes().Select(CharacterCase.Upper)));

    /// <summary>Gives the text in lower case, with a capital sigma at the end of a word as <c>ς</c>.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The text in lower case.</returns>
    public static string ToLower(string text) => WithBytesOf(text, new WordCaser(text).Lower());

    /// <summary>Gives the text with its first character in upper case and all the others in lower case, one character for each.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The text in sentence case.</returns>
    public static string ToSentence(string text) =>
        string.Concat(text.EnumerateRunes().Select((character, index) => index == 0 ? CharacterCase.SimpleUpper(character) : CharacterCase.SimpleLower(character)));

    /// <summary>Gives the text with the first letter of each word in title case and the others in lower case.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The text in title case.</returns>
    public static string ToTitle(string text) => WithBytesOf(text, new WordCaser(text).Title());

    /// <summary>Puts back the bytes that are not UTF-8, which went through as U+FFFD. No other character becomes one, or is made from one.</summary>
    private static string WithBytesOf(string text, string cased)
    {
        Queue<char> replaced = new(text.Where((unit, index) => unit == '\uFFFD' || (MillerTextEncoding.IsLoneByte(unit) && (index == 0 || !char.IsHighSurrogate(text[index - 1])))));
        return string.Concat(cased.Select(unit => unit == '\uFFFD' ? replaced.Dequeue() : unit));
    }

    private string Lower()
    {
        while (this.position < this.characters.Length)
        {
            CaseClass type = this.CurrentClass();
            if (this.isInsideWord)
            {
                this.WriteLowerInsideWord();
                this.isInsideWord = (type & (CaseClass.Cased | CaseClass.CaseIgnorable)) != 0;
            }
            else
            {
                this.isInsideWord = type.HasFlag(CaseClass.Cased);
                this.Write(CharacterCase.Lower(this.characters[this.position]));
            }
        }

        return this.output.ToString();
    }

    private string Title()
    {
        bool followsMidWord = false;
        while (this.position < this.characters.Length)
        {
            CaseClass type = this.CurrentClass();
            bool isMidWord = type.HasFlag(CaseClass.MidWord);
            this.isInsideWord &= !(followsMidWord && isMidWord);
            followsMidWord = isMidWord;
            if (type.HasFlag(CaseClass.Cased))
            {
                this.WriteLetterOfTitle();
            }
            else
            {
                this.isInsideWord &= !type.HasFlag(CaseClass.Break);
                this.Write(this.characters[this.position].ToString());
            }
        }

        return this.output.ToString();
    }

    private void WriteLetterOfTitle()
    {
        if (this.isInsideWord)
        {
            this.WriteLowerInsideWord();
            return;
        }

        this.isInsideWord = true;
        this.Write(CharacterCase.Title(this.characters[this.position]));
    }

    private void WriteLowerInsideWord()
    {
        if (this.characters[this.position] == CapitalSigma)
        {
            this.WriteSigma();
            return;
        }

        this.Write(CharacterCase.Lower(this.characters[this.position]));
    }

    /// <summary>Writes a capital sigma as <c>σ</c> when a letter follows, otherwise as <c>ς</c>, and the characters skipped to find out as they are.</summary>
    private void WriteSigma()
    {
        int sigmaIndex = this.output.Length;
        this.Write("ς");
        bool followsMidWord = false;
        int end = Math.Min(this.position + LongestLookahead, this.characters.Length);
        while (this.position < end)
        {
            CaseClass type = this.CurrentClass();
            if (!type.HasFlag(CaseClass.CaseIgnorable))
            {
                this.output[sigmaIndex] = type.HasFlag(CaseClass.Cased) ? 'σ' : 'ς';
                return;
            }

            bool isMidWord = type.HasFlag(CaseClass.MidWord);
            this.isInsideWord &= !((followsMidWord && isMidWord) || type.HasFlag(CaseClass.Break));
            followsMidWord = isMidWord;
            this.Write(this.characters[this.position].ToString());
        }
    }

    private CaseClass CurrentClass() => CaseClassRuns.Of(this.characters[this.position].Value);

    private void Write(string text)
    {
        this.output.Append(text);
        this.position++;
    }
}
