// Ported to C# from scannerc.go of go.yaml.in/yaml/v3 v3.0.6 (MIT, Kirill Simonov and Canonical Ltd), and changed. See Licences/.
namespace Snip.Miller.Yaml.Scanning;

/// <summary>
/// The blanks and line breaks between two words of a scalar that is not a block. They are kept until the next word
/// shows that they are inside the scalar: blanks in a line stay as they are, one line break becomes a space, and of
/// more line breaks the first is dropped.
/// </summary>
internal sealed class YamlFoldedSpace(YamlCharacterInput input)
{
    private readonly YamlTextBuilder blanks = new();
    private readonly YamlTextBuilder firstBreak = new();
    private readonly YamlTextBuilder laterBreaks = new();

    /// <summary>Gets a value indicating whether a line break was taken and not yet folded.</summary>
    public bool HasBreak { get; private set; }

    /// <summary>Drops the blanks before the next word, because the line ended with a backslash.</summary>
    public void StartAfterEscapedBreak() => this.HasBreak = true;

    /// <summary>Takes the blanks and line breaks ahead.</summary>
    /// <param name="indent">The column before which a tab may not indent a line.</param>
    /// <param name="start">Where the scalar starts.</param>
    public void Take(long indent, YamlMark start)
    {
        input.Require(1);
        while (true)
        {
            if (input.IsBlank(0))
            {
                this.TakeBlank(indent, start);
            }
            else if (input.IsBreak(0))
            {
                this.TakeBreak();
            }
            else
            {
                return;
            }

            input.Require(1);
        }
    }

    /// <summary>Adds what the blanks and line breaks stand for to the text, and forgets them.</summary>
    public void FoldInto(YamlTextBuilder text)
    {
        if (!this.HasBreak)
        {
            text.TakeFrom(this.blanks);
            return;
        }

        if (!this.firstBreak.StartsWithLineFeed)
        {
            text.TakeFrom(this.firstBreak);
        }
        else if (this.laterBreaks.Length == 0)
        {
            text.Append((byte)' ');
        }

        text.TakeFrom(this.laterBreaks);
        this.firstBreak.Clear();
        this.HasBreak = false;
    }

    private void TakeBlank(long indent, YamlMark start)
    {
        if (!this.HasBreak)
        {
            input.ReadInto(this.blanks);
            return;
        }

        if (input.Mark.Column < indent && input[0] == '\t')
        {
            throw YamlException.FromScanner(start, input.Mark, "found a tab character that violates indentation");
        }

        input.Skip();
    }

    private void TakeBreak()
    {
        this.blanks.Clear();
        input.ReadBreakInto(this.HasBreak ? this.laterBreaks : this.firstBreak);
        this.HasBreak = true;
    }
}
