namespace Snip.Miller.Formats.Yaml.Input;

/// <summary>What a scalar was read as, in the order mlr's errors list keys of different kinds (measured).</summary>
internal enum YamlScalarKind
{
    /// <summary>Null: <c>~</c>, <c>null</c> or nothing.</summary>
    Null,

    /// <summary>Text.</summary>
    Text,

    /// <summary>A whole number above the largest signed 64-bit one.</summary>
    UnsignedInteger,

    /// <summary>A signed 64-bit whole number.</summary>
    Integer,

    /// <summary>A floating-point number.</summary>
    Float,

    /// <summary><c>true</c> or <c>false</c>.</summary>
    Boolean,

    /// <summary>A date, with or without a time.</summary>
    Timestamp,
}
