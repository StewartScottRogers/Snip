namespace Snip.Miller.Yaml.Scanning;

/// <summary>A place in the text, each part counted from zero in characters.</summary>
internal readonly record struct YamlMark(long Index, long Line, long Column);
