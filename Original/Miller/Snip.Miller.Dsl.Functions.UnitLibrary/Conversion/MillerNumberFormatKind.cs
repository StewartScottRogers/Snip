namespace Snip.Miller.Dsl.Functions.ConversionFunctions;

/// <summary>Which of Miller's <c>fmtnum</c> formatters a format string chooses.</summary>
internal enum MillerNumberFormatKind
{
    /// <summary><c>%d</c>, <c>%x</c>, <c>%X</c>, <c>%o</c>, <c>%O</c>, <c>%b</c>: the number as an int.</summary>
    Int,

    /// <summary><c>%_d</c>: the number as an int, thousands grouped.</summary>
    GroupedInt,

    /// <summary><c>%f</c>, <c>%F</c>, <c>%e</c>, <c>%E</c>, <c>%g</c>, <c>%G</c>: the number as a float.</summary>
    Float,

    /// <summary><c>%_f</c>: the number as a float, thousands grouped.</summary>
    GroupedFloat,

    /// <summary>Any other verb: the number's text through Go's string formatting.</summary>
    Text,
}
