namespace Snip.Miller.Yaml.Parsing;

/// <summary>What an event is.</summary>
internal enum YamlEventKind
{
    DocumentStart,
    DocumentEnd,
    StreamEnd,
    Alias,
    Scalar,
    SequenceStart,
    MappingStart,

    /// <summary>The innermost sequence or mapping ends.</summary>
    CollectionEnd,
}
