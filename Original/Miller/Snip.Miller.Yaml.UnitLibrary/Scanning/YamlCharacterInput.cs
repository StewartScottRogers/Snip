// Ported to C# from readerc.go, scannerc.go and yamlprivateh.go of go.yaml.in/yaml/v3 v3.0.6 (MIT, Kirill Simonov and Canonical Ltd), and changed. See Licences/.
using System.Text;

namespace Snip.Miller.Yaml.Scanning;

/// <summary>
/// The decoded characters ahead, as UTF-8, and the place in the text. Offsets are in bytes, and
/// <see cref="Require"/> counts characters, as in the library. A zero byte marks the end.
/// </summary>
internal sealed class YamlCharacterInput(YamlRawText raw)
{
    // At most 511 characters of up to 3 bytes wait here when a chunk of 512 bytes, decoded to at most 768, is added.
    private readonly byte[] window = new byte[4096];
    private int position;
    private int length;
    private int unread;
    private YamlMark mark;

    /// <summary>Gets the place of the next character.</summary>
    public YamlMark Mark => this.mark;

    /// <summary>Gets the number of line breaks taken since the last character that was not blank.</summary>
    public long BreaksSinceText { get; private set; }

    /// <summary>
    /// Gets a value indicating whether the decoded characters start with a byte order mark. The library looks at their
    /// start and not at the current character, so a second mark at the start of the text spoils the lines after it.
    /// </summary>
    public bool WindowStartsWithByteOrderMark => this.window.AsSpan(0, this.length).StartsWith("\uFEFF"u8);

    /// <summary>Gets a byte ahead. Never look past a zero: it is the end of the text.</summary>
    public byte this[int offset] => this.window[this.position + offset];

    /// <summary>Decodes more of the input unless this many characters are ready.</summary>
    public void Require(int characters)
    {
        if (this.unread < characters)
        {
            this.Fill(characters);
        }
    }

    /// <summary>Tells whether the byte is a space or a tab.</summary>
    public bool IsBlank(int offset) => this[offset] is (byte)' ' or (byte)'\t';

    /// <summary>Tells whether a line break starts at the byte.</summary>
    public bool IsBreak(int offset) => this[offset] switch
    {
        (byte)'\r' or (byte)'\n' => true,
        0xC2 => this[offset + 1] == 0x85,
        0xE2 => this[offset + 1] == 0x80 && this[offset + 2] is 0xA8 or 0xA9,
        _ => false,
    };

    /// <summary>Tells whether the text ends at the byte.</summary>
    public bool IsEnd(int offset) => this[offset] == 0;

    /// <summary>Tells whether a line break or the end of the text is at the byte.</summary>
    public bool IsBreakOrEnd(int offset) => this.IsEnd(offset) || this.IsBreak(offset);

    /// <summary>Tells whether a blank, a line break or the end of the text is at the byte.</summary>
    public bool IsBlankBreakOrEnd(int offset) => this.IsBlank(offset) || this.IsBreakOrEnd(offset);

    /// <summary>Tells whether the byte is a letter, a digit, <c>_</c> or <c>-</c>.</summary>
    public bool IsWord(int offset) => char.IsAsciiLetterOrDigit((char)this[offset]) || this[offset] is (byte)'_' or (byte)'-';

    /// <summary>Tells whether <c>---</c> or <c>...</c>, as given, stands alone at the start of the current line.</summary>
    public bool IsAtDocumentMarker(byte indicator) =>
        this.mark.Column == 0 && this[0] == indicator && this[1] == indicator && this[2] == indicator && this.IsBlankBreakOrEnd(3);

    /// <summary>Tells whether a line that starts or ends a document is next.</summary>
    public bool IsAtDocumentMarker() => this.IsAtDocumentMarker((byte)'-') || this.IsAtDocumentMarker((byte)'.');

    /// <summary>Steps over one character that is not a line break.</summary>
    public void Skip() => this.Advance(this.WidthOfNext());

    /// <summary>Steps over this many characters.</summary>
    public void Skip(int characters)
    {
        for (int skipped = 0; skipped < characters; skipped++)
        {
            this.Skip();
        }
    }

    /// <summary>Steps over spaces and tabs.</summary>
    public void SkipBlanks()
    {
        this.Require(1);
        while (this.IsBlank(0))
        {
            this.Skip();
            this.Require(1);
        }
    }

    /// <summary>Steps over the rest of the line, but not its break.</summary>
    public void SkipToBreakOrEnd()
    {
        this.Require(1);
        while (!this.IsBreakOrEnd(0))
        {
            this.Skip();
            this.Require(1);
        }
    }

    /// <summary>Steps over a line break, if one is next.</summary>
    public void SkipBreak()
    {
        if (this.IsBreak(0))
        {
            this.Require(2);
            this.AdvanceLine();
        }
    }

    /// <summary>At the end of the text, moves the place to a new line unless a line has just started.</summary>
    public void EndLastLine()
    {
        if (this.mark.Column != 0)
        {
            this.mark = new YamlMark(this.mark.Index, this.mark.Line + 1, 0);
        }
    }

    /// <summary>Moves one character that is not a line break to the end of the text.</summary>
    public void ReadInto(YamlTextBuilder text)
    {
        int width = this.WidthOfNext();
        text.Append(this.window.AsSpan(this.position, width));
        this.Advance(width);
    }

    /// <summary>
    /// Moves a line break, if one is next, to the end of the text: a line separator or paragraph separator as it is,
    /// and any other break as a line feed.
    /// </summary>
    public void ReadBreakInto(YamlTextBuilder text)
    {
        if (!this.IsBreak(0))
        {
            return;
        }

        this.Require(2);
        text.Append(this[0] == 0xE2 ? this.window.AsSpan(this.position, 3) : "\n"u8);
        this.AdvanceLine();
    }

    private int WidthOfNext() => this[0] switch
    {
        < 0x80 => 1,
        < 0xE0 => 2,
        < 0xF0 => 3,
        _ => 4,
    };

    private void Advance(int width)
    {
        if (!this.IsBlank(0))
        {
            this.BreaksSinceText = 0;
        }

        this.position += width;
        this.unread--;
        this.mark = this.mark with { Index = this.mark.Index + 1, Column = this.mark.Column + 1 };
    }

    private void AdvanceLine()
    {
        int characters = this[0] == '\r' && this[1] == '\n' ? 2 : 1;
        this.position += characters == 2 ? 2 : this.WidthOfNext();
        this.unread -= characters;
        this.mark = new YamlMark(this.mark.Index + characters, this.mark.Line + 1, 0);
        this.BreaksSinceText++;
    }

    private void Fill(int characters)
    {
        raw.DetermineEncoding();
        this.window.AsSpan(this.position, this.length - this.position).CopyTo(this.window);
        this.length -= this.position;
        this.position = 0;
        this.DecodeChunk();
        while (this.unread < characters && !raw.HasEnded)
        {
            raw.Refill();
            this.DecodeChunk();
        }

        if (this.unread < characters)
        {
            // The end of the text counts as a character.
            this.Append(default);
        }
    }

    private void DecodeChunk()
    {
        while (!raw.IsExhausted)
        {
            int character = raw.Decode();
            if (character == YamlRawText.NeedsMoreBytes)
            {
                return;
            }

            this.Append(new Rune(character));
        }
    }

    private void Append(Rune character)
    {
        this.length += character.EncodeToUtf8(this.window.AsSpan(this.length));
        this.unread++;
    }
}
