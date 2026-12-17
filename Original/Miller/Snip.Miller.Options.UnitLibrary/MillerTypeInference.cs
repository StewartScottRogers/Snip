namespace Snip.Miller.Options;

/// <summary>How Miller infers the type of field values read from data.</summary>
public enum MillerTypeInference
{
    /// <summary>Decimal and hexadecimal integers, floats and strings (the default).</summary>
    Default,

    /// <summary>Every value is a string (<c>--infer-none</c>, <c>-S</c>).</summary>
    StringOnly,

    /// <summary>Integers are read as floats (<c>--infer-int-as-float</c>, <c>-A</c>).</summary>
    IntAsFloat,

    /// <summary>Leading-zero integers are octal (<c>--infer-octal</c>, <c>-O</c>).</summary>
    OctalAsInt,
}
