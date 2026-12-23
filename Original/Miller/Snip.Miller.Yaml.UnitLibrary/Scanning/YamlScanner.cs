// Ported to C# from scannerc.go of go.yaml.in/yaml/v3 v3.0.6 (MIT, Kirill Simonov and Canonical Ltd), and changed. See Licences/.
namespace Snip.Miller.Yaml.Scanning;

/// <summary>
/// Turns the text into tokens, a few ahead of the parser. It adds the tokens for the start and end of block
/// collections, which the text shows only by indentation, and for keys without <c>?</c>.
/// </summary>
internal sealed class YamlScanner
{
    private const int DeepestLevel = 10000;

    // The library looks two tokens past the current one.
    private const int LookAhead = 3;

    private readonly YamlCharacterInput input;
    private readonly YamlTokenQueue tokens = new();
    private readonly YamlSimpleKeys keys;
    private readonly Stack<long> outerIndents = new();

    // What to do for each character that may start something other than a plain scalar.
    private readonly Dictionary<byte, Action> fetchers;

    // The column of the innermost block collection, or -1.
    private long indent = -1;
    private int flowLevel;
    private bool simpleKeyAllowed = true;
    private bool headIsReady;

    public YamlScanner(YamlCharacterInput input)
    {
        this.input = input;
        this.keys = new YamlSimpleKeys(input, this.tokens);
        this.fetchers = new Dictionary<byte, Action>
        {
            [(byte)'['] = () => this.OpenFlow(YamlTokenKind.FlowSequenceStart),
            [(byte)'{'] = () => this.OpenFlow(YamlTokenKind.FlowMappingStart),
            [(byte)']'] = () => this.CloseFlow(YamlTokenKind.FlowSequenceEnd),
            [(byte)'}'] = () => this.CloseFlow(YamlTokenKind.FlowMappingEnd),
            [(byte)','] = this.FetchFlowEntry,
            [(byte)'-'] = this.FetchBlockEntry,
            [(byte)'?'] = this.FetchKey,
            [(byte)':'] = this.FetchValue,
            [(byte)'*'] = () => this.FetchAnchor(YamlTokenKind.Alias),
            [(byte)'&'] = () => this.FetchAnchor(YamlTokenKind.Anchor),
            [(byte)'!'] = this.FetchTag,
            [(byte)'|'] = this.FetchBlockScalar,
            [(byte)'>'] = this.FetchBlockScalar,
            [(byte)'\''] = this.FetchQuotedScalar,
            [(byte)'"'] = this.FetchQuotedScalar,
        };
        this.AddHere(YamlTokenKind.StreamStart);
    }

    /// <summary>Gives the next token and leaves it in place.</summary>
    public YamlToken Peek()
    {
        while (!this.headIsReady)
        {
            if (this.tokens.Count >= LookAhead && !this.keys.HeadMayBeKey)
            {
                this.headIsReady = true;
            }
            else
            {
                this.FetchNext();
            }
        }

        return this.tokens.Head;
    }

    /// <summary>Steps over the token <see cref="Peek"/> gave.</summary>
    public void Take()
    {
        this.tokens.Take();
        this.headIsReady = false;
    }

    private void AddHere(YamlTokenKind kind) => this.tokens.Add(new YamlToken(kind, this.input.Mark));

    private void AddIndicator(YamlTokenKind kind, int length = 1)
    {
        this.AddHere(kind);
        this.input.Skip(length);
    }

    private void FetchNext()
    {
        YamlMark endOfLast = this.input.Mark;
        this.SkipToNextToken();
        this.CloseBlocksDeeperThan(this.input.Mark.Column, endOfLast);
        this.input.Require(4);
        if (this.TryFetchDocumentSyntax())
        {
            return;
        }

        this.FetchContent();
        if (this.tokens.Last.Kind != YamlTokenKind.BlockEntry)
        {
            YamlCommentScanner.SkipLineComment(this.input);
        }
    }

    private void SkipToNextToken()
    {
        do
        {
            this.input.Require(1);
            if (this.input.Mark.Column == 0 && this.input.WindowStartsWithByteOrderMark)
            {
                this.input.Skip();
            }

            this.SkipSpaces();
            if (this.input[0] == '#')
            {
                YamlCommentScanner.SkipCommentLines(this.input);
            }
        }
        while (this.TrySkipBreak());
    }

    // A tab may not indent a line of a block collection.
    private void SkipSpaces()
    {
        bool tabsAllowed = this.flowLevel > 0 || !this.simpleKeyAllowed;
        this.input.Require(1);
        while (this.input[0] == ' ' || (tabsAllowed && this.input[0] == '\t'))
        {
            this.input.Skip();
            this.input.Require(1);
        }
    }

    private bool TrySkipBreak()
    {
        if (!this.input.IsBreak(0))
        {
            return false;
        }

        this.input.SkipBreak();
        this.simpleKeyAllowed |= this.flowLevel == 0;
        return true;
    }

    private bool TryFetchDocumentSyntax()
    {
        if (this.input.IsEnd(0))
        {
            this.input.EndLastLine();
            this.LeaveBlocks();
            this.AddHere(YamlTokenKind.StreamEnd);
            return true;
        }

        if (this.input.Mark.Column == 0 && this.input[0] == '%')
        {
            this.LeaveBlocks();
            this.tokens.Add(YamlDirectiveScanner.Scan(this.input));
            return true;
        }

        if (!this.input.IsAtDocumentMarker())
        {
            return false;
        }

        this.LeaveBlocks();
        this.AddIndicator(this.input[0] == '-' ? YamlTokenKind.DocumentStart : YamlTokenKind.DocumentEnd, length: 3);
        return true;
    }

    private void LeaveBlocks()
    {
        this.CloseBlocksDeeperThan(-1, this.input.Mark);
        this.keys.Remove();
        this.simpleKeyAllowed = false;
    }

    private void FetchContent()
    {
        byte first = this.input[0];
        if (this.fetchers.TryGetValue(first, out Action? fetch) && this.IsIndicatorHere(first))
        {
            fetch();
        }
        else
        {
            this.FetchPlainScalar();
        }
    }

    // Some indicators are ordinary text outside brackets, or when text follows them, and '|' and '>' are none inside brackets.
    private bool IsIndicatorHere(byte indicator) => "-?:"u8.Contains(indicator)
        ? this.input.IsBlankBreakOrEnd(1) || (this.flowLevel > 0 && indicator != '-')
        : this.flowLevel == 0 || !"|>"u8.Contains(indicator);

    private void FetchFlowEntry()
    {
        this.keys.Remove();
        this.simpleKeyAllowed = true;
        this.AddIndicator(YamlTokenKind.FlowEntry);
    }

    private void OpenFlow(YamlTokenKind kind)
    {
        this.SaveSimpleKey();
        this.keys.Open();
        this.flowLevel++;
        this.ThrowIfTooDeep(this.flowLevel);
        this.simpleKeyAllowed = true;
        this.AddIndicator(kind);
    }

    private void CloseFlow(YamlTokenKind kind)
    {
        this.keys.Remove();
        if (this.flowLevel > 0)
        {
            this.flowLevel--;
            this.keys.Close();
        }

        this.simpleKeyAllowed = false;
        this.AddIndicator(kind);
    }

    private void FetchBlockEntry()
    {
        // Inside brackets the parser rejects it, because it can say where the bracket is.
        this.OpenBlockHere(YamlTokenKind.BlockSequenceStart, "block sequence entries are not allowed in this context");
        this.keys.Remove();
        this.simpleKeyAllowed = true;
        this.AddIndicator(YamlTokenKind.BlockEntry);
    }

    private void FetchKey()
    {
        this.OpenBlockHere(YamlTokenKind.BlockMappingStart, "mapping keys are not allowed in this context");
        this.keys.Remove();
        this.simpleKeyAllowed = this.flowLevel == 0;
        this.AddIndicator(YamlTokenKind.Key);
    }

    private void FetchValue()
    {
        if (this.keys.TryTake(out long tokenNumber, out YamlMark mark))
        {
            this.tokens.Insert(tokenNumber, new YamlToken(YamlTokenKind.Key, mark));
            this.OpenBlock(mark, tokenNumber, YamlTokenKind.BlockMappingStart);
            this.simpleKeyAllowed = false;
        }
        else
        {
            this.OpenBlockHere(YamlTokenKind.BlockMappingStart, "mapping values are not allowed in this context");
            this.simpleKeyAllowed = this.flowLevel == 0;
        }

        this.AddIndicator(YamlTokenKind.Value);
    }

    private void FetchBlockScalar()
    {
        this.keys.Remove();
        this.simpleKeyAllowed = true;
        this.tokens.Add(YamlBlockScalarScanner.Scan(this.input, this.indent));
    }

    private void FetchAnchor(YamlTokenKind kind)
    {
        this.SaveSimpleKey();
        this.tokens.Add(YamlTagScanner.ScanAnchor(this.input, kind));
    }

    private void FetchTag()
    {
        this.SaveSimpleKey();
        this.tokens.Add(YamlTagScanner.ScanTag(this.input));
    }

    private void FetchQuotedScalar()
    {
        this.SaveSimpleKey();
        this.tokens.Add(YamlQuotedScalarScanner.Scan(this.input));
    }

    private void FetchPlainScalar()
    {
        if (!this.CanStartPlainScalar())
        {
            throw YamlException.FromScanner(this.input.Mark, this.input.Mark, "found character that cannot start any token");
        }

        this.SaveSimpleKey();
        this.tokens.Add(YamlPlainScalarScanner.Scan(this.input, this.indent + 1, this.flowLevel > 0, out bool endedAfterBreak));
        this.simpleKeyAllowed |= endedAfterBreak;
    }

    // '-', '?' and ':' come here only when text follows them, and '|' and '>' only inside brackets.
    private bool CanStartPlainScalar() =>
        !this.input.IsBlank(0) && !"|>%@`"u8.Contains(this.input[0]);

    private void SaveSimpleKey()
    {
        if (this.simpleKeyAllowed)
        {
            this.keys.Save(required: this.flowLevel == 0 && this.indent == this.input.Mark.Column);
        }

        this.simpleKeyAllowed = false;
    }

    private void OpenBlockHere(YamlTokenKind kind, string problemWhenNotAllowed)
    {
        if (this.flowLevel == 0 && !this.simpleKeyAllowed)
        {
            throw YamlException.FromScanner(this.input.Mark, this.input.Mark, problemWhenNotAllowed);
        }

        this.OpenBlock(this.input.Mark, this.tokens.NextNumber, kind);
    }

    private void OpenBlock(YamlMark mark, long tokenNumber, YamlTokenKind kind)
    {
        if (this.flowLevel > 0 || this.indent >= mark.Column)
        {
            return;
        }

        this.outerIndents.Push(this.indent);
        this.indent = mark.Column;
        this.ThrowIfTooDeep(this.outerIndents.Count);
        this.tokens.Insert(tokenNumber, new YamlToken(kind, mark));
    }

    private void CloseBlocksDeeperThan(long column, YamlMark end)
    {
        while (this.flowLevel == 0 && this.indent > column)
        {
            this.tokens.Add(new YamlToken(YamlTokenKind.BlockEnd, end));
            this.indent = this.outerIndents.Pop();
        }
    }

    private void ThrowIfTooDeep(int level)
    {
        if (level > DeepestLevel)
        {
            throw YamlException.FromScanner(this.keys.InnermostMark, this.input.Mark, $"exceeded max depth of {DeepestLevel}");
        }
    }
}
