// Ported to C# from resolve.go of go.yaml.in/yaml/v3 v3.0.6 (Apache-2.0, Canonical Ltd), and changed. See Licences/.
namespace Snip.Miller.Yaml.Nodes;

/// <summary>
/// The tag written on a node, with its handle replaced. A <c>%TAG</c> line can give one long prefix to very many tags,
/// so the prefix is shared and joined only when the text is asked for.
/// </summary>
public sealed class YamlTag
{
    private const string LongPrefix = "tag:yaml.org,2002:";

    private readonly string prefix;
    private readonly string suffix;

    internal YamlTag(string prefix, string suffix)
    {
        this.prefix = prefix;
        this.suffix = suffix;
    }

    /// <summary>Gets a value indicating whether the tag is only <c>!</c>, which the library treats as no tag.</summary>
    internal bool IsNonSpecific => this.Is("!");

    /// <summary>Tells whether this is the given tag, without joining a long one.</summary>
    /// <param name="shortTag">A tag in its short form, such as <c>!!str</c>.</param>
    /// <returns>True when <see cref="ToString"/> is that text.</returns>
    public bool Is(string shortTag)
    {
        ArgumentNullException.ThrowIfNull(shortTag);
        long length = (long)this.prefix.Length + this.suffix.Length;
        return length <= (long)LongPrefix.Length + shortTag.Length && this.ToString() == shortTag;
    }

    /// <summary>Gives the whole tag, with YAML's own prefix shortened to <c>!!</c>.</summary>
    /// <returns>The tag, such as <c>!!str</c> or <c>!mine</c>.</returns>
    public override string ToString()
    {
        string whole = this.prefix + this.suffix;
        return whole.StartsWith(LongPrefix, StringComparison.Ordinal) ? string.Concat("!!", whole.AsSpan(LongPrefix.Length)) : whole;
    }
}
