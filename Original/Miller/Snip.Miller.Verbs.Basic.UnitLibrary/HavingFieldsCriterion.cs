namespace Snip.Miller.Verbs.Basic;

/// <summary>Which test <c>having-fields</c> applies to a record's field names.</summary>
internal enum HavingFieldsCriterion
{
    /// <summary><c>--at-least</c>: every given name is a field.</summary>
    AtLeast,

    /// <summary><c>--which-are</c>: the fields are exactly the given names.</summary>
    WhichAre,

    /// <summary><c>--at-most</c>: every field is a given name.</summary>
    AtMost,

    /// <summary><c>--all-matching</c>: every field name matches the regex.</summary>
    AllMatching,

    /// <summary><c>--any-matching</c>: some field name matches the regex.</summary>
    AnyMatching,

    /// <summary><c>--none-matching</c>: no field name matches the regex.</summary>
    NoneMatching,
}
