// Ported to C# from scannerc.go of go.yaml.in/yaml/v3 v3.0.6 (MIT, Kirill Simonov and Canonical Ltd), and changed. See Licences/.
using Snip.Miller.Yaml.Nodes;

namespace Snip.Miller.Yaml.Scanning;

/// <summary>Reads a literal (<c>|</c>) or folded (<c>&gt;</c>) block scalar.</summary>
internal sealed class YamlBlockScalarScanner
{
    private readonly YamlCharacterInput input;
    private readonly YamlMark start;
    private readonly long parentIndent;
    private readonly bool folds;
    private readonly YamlTextBuilder text = new();
    private readonly YamlTextBuilder lineEnd = new();
    private readonly YamlTextBuilder emptyLines = new();

    // Zero until the first line with text shows it.
    private long indent;

    private YamlBlockScalarScanner(YamlCharacterInput input, long parentIndent)
    {
        this.input = input;
        this.parentIndent = parentIndent;
        this.start = input.Mark;
        this.folds = input[0] == '>';
    }

    /// <summary>Reads the scalar whose <c>|</c> or <c>&gt;</c> is here.</summary>
    /// <param name="input">The text.</param>
    /// <param name="parentIndent">The column of the collection the scalar is in, or -1.</param>
    /// <returns>The scalar.</returns>
    public static YamlToken Scan(YamlCharacterInput input, long parentIndent) => new YamlBlockScalarScanner(input, parentIndent).Scan();

    private YamlToken Scan()
    {
        byte chomping = this.ReadHeader();
        this.TakeEmptyLines();
        bool lastLineIndented = false;
        this.input.Require(1);
        while (this.input.Mark.Column == this.indent && !this.input.IsEnd(0))
        {
            bool indented = this.input.IsBlank(0);
            this.JoinLines(keepsBreak: !this.folds || lastLineIndented || indented);
            lastLineIndented = indented;
            this.ReadLine();
            this.TakeEmptyLines();
        }

        this.Chomp(chomping);
        return new YamlToken(YamlTokenKind.Scalar, this.start)
        {
            Value = this.text.ToString(),
            Style = this.folds ? YamlScalarStyle.Folded : YamlScalarStyle.Literal,
        };
    }

    /// <summary>Reads the first line: a chomping sign and an indentation digit in either order, then only a comment.</summary>
    private byte ReadHeader()
    {
        this.input.Skip();
        this.input.Require(1);
        byte chomping = this.ReadChomping();
        this.ReadIndentation();
        if (chomping == 0)
        {
            chomping = this.ReadChomping();
        }

        this.input.SkipBlanks();
        if (this.input[0] == '#')
        {
            this.input.SkipToBreakOrEnd();
        }

        if (!this.input.IsBreakOrEnd(0))
        {
            throw this.Error("did not find expected comment or line break");
        }

        this.input.SkipBreak();
        return chomping;
    }

    private byte ReadChomping()
    {
        byte sign = this.input[0];
        if (sign is not ((byte)'+' or (byte)'-'))
        {
            return 0;
        }

        this.input.Skip();
        this.input.Require(1);
        return sign;
    }

    private void ReadIndentation()
    {
        byte digit = this.input[0];
        if (!char.IsAsciiDigit((char)digit))
        {
            return;
        }

        if (digit == '0')
        {
            throw this.Error("found an indentation indicator equal to 0");
        }

        this.indent = Math.Max(this.parentIndent, 0) + digit - '0';
        this.input.Skip();
        this.input.Require(1);
    }

    private void JoinLines(bool keepsBreak)
    {
        if (keepsBreak || !this.lineEnd.StartsWithLineFeed)
        {
            this.text.TakeFrom(this.lineEnd);
        }
        else if (this.emptyLines.Length == 0)
        {
            this.text.Append((byte)' ');
        }

        this.lineEnd.Clear();
        this.text.TakeFrom(this.emptyLines);
    }

    private void ReadLine()
    {
        while (!this.input.IsBreakOrEnd(0))
        {
            this.input.ReadInto(this.text);
            this.input.Require(1);
        }

        this.input.ReadBreakInto(this.lineEnd);
    }

    /// <summary>Takes the empty lines ahead and the indentation of the line after them, which sets the scalar's own if it is not known yet.</summary>
    private void TakeEmptyLines()
    {
        this.SkipIndentation();
        long deepest = this.input.Mark.Column;
        while (this.input.IsBreak(0))
        {
            this.input.ReadBreakInto(this.emptyLines);
            this.SkipIndentation();
            deepest = Math.Max(deepest, this.input.Mark.Column);
        }

        if (this.indent == 0)
        {
            this.indent = Math.Max(Math.Max(deepest, this.parentIndent + 1), 1);
        }
    }

    private void SkipIndentation()
    {
        this.input.Require(1);
        while (this.IsInIndentation && this.input[0] == ' ')
        {
            this.input.Skip();
            this.input.Require(1);
        }

        if (this.IsInIndentation && this.input[0] == '\t')
        {
            throw this.Error("found a tab character where an indentation space is expected");
        }
    }

    private bool IsInIndentation => this.indent == 0 || this.input.Mark.Column < this.indent;

    private void Chomp(byte chomping)
    {
        if (chomping != '-')
        {
            this.text.TakeFrom(this.lineEnd);
        }

        if (chomping == '+')
        {
            this.text.TakeFrom(this.emptyLines);
        }
    }

    private YamlException Error(string problem) => YamlException.FromScanner(this.start, this.input.Mark, problem);
}
