using System.Numerics;
using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Agate.Json;

/// <summary>
/// The names Python gives the types of the values a table cell or a JSON document holds: <see langword="null"/>
/// (<c>None</c>), a <see cref="bool"/>, a <see cref="BigInteger"/> (<c>int</c>), a <see cref="double"/>
/// (<c>float</c>), a <see cref="string"/>, a <see cref="List{T}"/> of values (<c>list</c>), a
/// <see cref="PythonDict"/>, or one of agate's <see cref="PythonDecimal"/>, <see cref="PythonDate"/>,
/// <see cref="PythonDateTime"/> and <see cref="PythonTimeDelta"/>.
/// </summary>
public static class PythonTypeNames
{
    private static readonly Dictionary<Type, string> TypeNames = new()
    {
        [typeof(bool)] = "bool",
        [typeof(BigInteger)] = "int",
        [typeof(double)] = "float",
        [typeof(string)] = "str",
        [typeof(List<object?>)] = "list",
        [typeof(PythonDict)] = "dict",
        [typeof(PythonDecimal)] = "decimal.Decimal",
        [typeof(PythonDate)] = "datetime.date",
        [typeof(PythonDateTime)] = "datetime.datetime",
        [typeof(PythonTimeDelta)] = "datetime.timedelta",
    };

    /// <summary>The type's <c>tp_name</c>, as CPython's C messages print it (<c>decimal.Decimal</c>, <c>datetime.date</c>).</summary>
    /// <param name="value">The value.</param>
    /// <returns>The name.</returns>
    public static string TypeName(object? value) => value is null ? "NoneType" : TypeNames[value.GetType()];

    /// <summary>The type's <c>__name__</c>, as <c>value.__class__.__name__</c> gives it (<c>Decimal</c>, <c>date</c>).</summary>
    /// <param name="value">The value.</param>
    /// <returns>The name.</returns>
    public static string ClassName(object? value)
    {
        string typeName = TypeName(value);
        return typeName[(typeName.LastIndexOf('.') + 1)..];
    }
}
