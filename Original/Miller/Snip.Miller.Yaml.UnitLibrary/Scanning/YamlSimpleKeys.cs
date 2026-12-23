// Ported to C# from scannerc.go of go.yaml.in/yaml/v3 v3.0.6 (MIT, Kirill Simonov and Canonical Ltd), and changed. See Licences/.
namespace Snip.Miller.Yaml.Scanning;

/// <summary>
/// The keys written without <c>?</c>. Such a key is known only once its <c>:</c> is found, so the place where one may
/// have started is kept, one for each level of brackets.
/// </summary>
internal sealed class YamlSimpleKeys(YamlCharacterInput input, YamlTokenQueue tokens)
{
    private const int LongestKey = 1024;

    private readonly List<PossibleKey> levels = [new PossibleKey(0, default)];

    // Which possible key starts at a token, so that the token waits until the key is decided.
    private readonly Dictionary<long, PossibleKey> keysByToken = [];

    /// <summary>Gets the place kept for the innermost level.</summary>
    public YamlMark InnermostMark => this.levels[^1].Mark;

    /// <summary>Gets a value indicating whether the first token that waits may still turn out to start a key.</summary>
    public bool HeadMayBeKey => this.keysByToken.TryGetValue(tokens.HeadNumber, out PossibleKey? key) && this.IsStillPossible(key);

    /// <summary>Notes that the next token may start a key.</summary>
    /// <param name="required">Whether the text is wrong when it does not.</param>
    public void Save(bool required)
    {
        this.Remove();
        PossibleKey key = new(tokens.NextNumber, input.Mark) { IsPossible = true, IsRequired = required };
        this.levels[^1] = key;
        this.keysByToken[key.TokenNumber] = key;
    }

    /// <summary>Gives up on the key of the innermost level.</summary>
    public void Remove()
    {
        PossibleKey key = this.levels[^1];
        if (key.IsPossible)
        {
            this.ThrowIfRequired(key);
            this.Forget(key);
        }
    }

    /// <summary>Takes the key of the innermost level, now that its <c>:</c> is found.</summary>
    /// <param name="tokenNumber">The number of the key's first token.</param>
    /// <param name="mark">Where the key starts.</param>
    /// <returns>False when no key could have started.</returns>
    public bool TryTake(out long tokenNumber, out YamlMark mark)
    {
        PossibleKey key = this.levels[^1];
        (tokenNumber, mark) = (key.TokenNumber, key.Mark);
        if (!this.IsStillPossible(key))
        {
            return false;
        }

        this.Forget(key);
        return true;
    }

    /// <summary>Starts a level for a bracket or brace.</summary>
    public void Open() => this.levels.Add(new PossibleKey(tokens.NextNumber, input.Mark));

    /// <summary>
    /// Ends the innermost level. When no key was saved in it, its number is that of its bracket, so the key
    /// <c>{?}</c> is no longer waited for. The library has this fault too, and rejects <c>{?}: x</c>.
    /// </summary>
    public void Close()
    {
        this.keysByToken.Remove(this.levels[^1].TokenNumber);
        this.levels.RemoveAt(this.levels.Count - 1);
    }

    private void ThrowIfRequired(PossibleKey key)
    {
        if (key.IsRequired)
        {
            throw YamlException.FromScanner(key.Mark, input.Mark, "could not find expected ':'");
        }
    }

    private void Forget(PossibleKey key)
    {
        key.IsPossible = false;
        this.keysByToken.Remove(key.TokenNumber);
    }

    // A key must be on one line and at most 1,024 characters long.
    private bool IsStillPossible(PossibleKey key)
    {
        if (key.IsPossible && (key.Mark.Line < input.Mark.Line || key.Mark.Index + LongestKey < input.Mark.Index))
        {
            this.ThrowIfRequired(key);
            this.Forget(key);
        }

        return key.IsPossible;
    }

    private sealed class PossibleKey(long tokenNumber, YamlMark mark)
    {
        public long TokenNumber => tokenNumber;

        public YamlMark Mark => mark;

        public bool IsPossible { get; set; }

        public bool IsRequired { get; init; }
    }
}
