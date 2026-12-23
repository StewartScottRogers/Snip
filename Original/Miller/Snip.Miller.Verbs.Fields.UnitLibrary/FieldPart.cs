namespace Snip.Miller.Verbs.Fields;

/// <summary>Which part of a field a verb changes.</summary>
internal enum FieldPart
{
    /// <summary>The name and the value.</summary>
    NamesAndValues,

    /// <summary>The name only (<c>-k</c>).</summary>
    Names,

    /// <summary>The value only (<c>-v</c>).</summary>
    Values,
}
