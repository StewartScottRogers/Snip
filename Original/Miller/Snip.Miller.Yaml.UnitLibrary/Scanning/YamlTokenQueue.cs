// Ported to C# from apic.go and scannerc.go of go.yaml.in/yaml/v3 v3.0.6 (MIT, Kirill Simonov and Canonical Ltd), and changed. See Licences/.
namespace Snip.Miller.Yaml.Scanning;

/// <summary>Tokens found and not yet taken, numbered from the start of the text.</summary>
internal sealed class YamlTokenQueue
{
    private readonly List<YamlToken> tokens = [];
    private int head;

    /// <summary>Gets how many tokens wait.</summary>
    public int Count => this.tokens.Count - this.head;

    /// <summary>Gets the number of the first token that waits.</summary>
    public long HeadNumber { get; private set; }

    /// <summary>Gets the number the next token added at the end will have.</summary>
    public long NextNumber => this.HeadNumber + this.Count;

    /// <summary>Gets the first token that waits.</summary>
    public YamlToken Head => this.tokens[this.head];

    /// <summary>Gets the last token added at the end.</summary>
    public YamlToken Last => this.tokens[^1];

    /// <summary>Adds a token at the end.</summary>
    public void Add(YamlToken token) => this.tokens.Add(token);

    /// <summary>Adds a token before the one with this number, or at the end when that one is already taken.</summary>
    public void Insert(long number, YamlToken token)
    {
        long offset = number - this.HeadNumber;
        this.tokens.Insert(offset < 0 ? this.tokens.Count : this.head + (int)offset, token);
    }

    /// <summary>Takes the first token.</summary>
    public void Take()
    {
        this.head++;
        this.HeadNumber++;

        // Moving the rest only when it is no more than what is dropped keeps the total work in line with the tokens.
        if (this.head > this.Count)
        {
            this.tokens.RemoveRange(0, this.head);
            this.head = 0;
        }
    }
}
