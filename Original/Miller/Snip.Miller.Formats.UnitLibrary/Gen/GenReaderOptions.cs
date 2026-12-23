namespace Snip.Miller.Formats.Gen;

/// <summary>The values of the <c>gen</c> pseudo-format's flags, as given: the reader parses them, and refuses one that is not a number, when it starts.</summary>
public sealed record GenReaderOptions
{
    /// <summary>Gets the name of the one field each record has (<c>--gen-field-name</c>).</summary>
    public string FieldName { get; init; } = "i";

    /// <summary>Gets the first value (<c>--gen-start</c>).</summary>
    public string Start { get; init; } = "1";

    /// <summary>Gets what is added from one record to the next (<c>--gen-step</c>); 0 generates without end.</summary>
    public string Step { get; init; } = "1";

    /// <summary>Gets the value no record goes past (<c>--gen-stop</c>).</summary>
    public string Stop { get; init; } = "100";
}
