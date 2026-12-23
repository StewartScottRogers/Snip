namespace Snip.Miller.Yaml.Nodes;

/// <summary>
/// A <c>*name</c> that stands for an earlier node. The target may be a collection that holds this alias, and aliases
/// can make a small text stand for a huge value: a caller that follows them needs a limit of its own.
/// </summary>
public sealed class YamlAliasNode : YamlNode
{
    internal YamlAliasNode(string name, YamlNode target)
    {
        this.Name = name;
        this.Target = target;
    }

    /// <summary>Gets the name after <c>*</c>.</summary>
    public string Name { get; }

    /// <summary>Gets the node that last took the name as its anchor before this alias.</summary>
    public YamlNode Target { get; }
}
