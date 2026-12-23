namespace Snip.Miller.Formats.Yaml.Input;

/// <summary>A decoded list or map, which cannot be a map's key.</summary>
internal abstract class YamlCollectionValue : YamlValue
{
    /// <summary>Gets the name of the Go type mlr holds the value in, which its error messages show.</summary>
    public abstract string GoTypeName { get; }
}
