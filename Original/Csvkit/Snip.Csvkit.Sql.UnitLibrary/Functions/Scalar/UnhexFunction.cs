using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Text;
using Snip.Csvkit.Sql.Functions.Registry;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Functions.Scalar;

/// <summary>
/// <c>unhex(X)</c> and <c>unhex(X,Y)</c> (<c>lang_corefunc.html</c>): the BLOB the hexadecimal text X spells, upper or
/// lower case. Characters of Y may appear between pairs of digits and are ignored; any other character, or a digit
/// without its pair, makes the result NULL. NULL when X or Y is NULL. Observed, sqlite3 3.50.4: a digit pair wins over an
/// ignored character (<c>unhex('aa', 'a')</c> is <c>X'AA'</c>); X is read as text, stopping at a NUL
/// (<c>unhex(x'00')</c> is an empty BLOB).
/// </summary>
/// <param name="argumentCount">1, or 2 with the characters to ignore.</param>
internal sealed class UnhexFunction(int argumentCount) : IScalarFunction
{
    /// <inheritdoc/>
    public string Name => "unhex";

    /// <inheritdoc/>
    public int ArgumentCount => argumentCount;

    /// <inheritdoc/>
    public SqlValue Invoke(IReadOnlyList<SqlValue> arguments)
    {
        if (SqlScalarArguments.AnyNull(arguments))
        {
            return SqlValue.Null;
        }

        string text = SqlScalarArguments.ToText(arguments[0]).Split('\0')[0];
        Rune[] ignored = arguments.Count == 2 ? SqlScalarArguments.Characters(SqlScalarArguments.ToText(arguments[1])) : [];
        return Decode(SqlScalarArguments.Characters(text), ignored);
    }

    [ModuleInitializer]
    [SuppressMessage("Usage", "CA2255", Justification = "ADR-0160: each function registers itself; no reflection, AOT-safe.")]
    internal static void Register()
    {
        SqlFunctionRegistry.BuiltIn.Add(new UnhexFunction(1));
        SqlFunctionRegistry.BuiltIn.Add(new UnhexFunction(2));
    }

    private static SqlValue Decode(Rune[] characters, Rune[] ignored)
    {
        List<byte> bytes = [];
        int index = 0;
        while (index < characters.Length)
        {
            if (IsHexDigit(characters, index))
            {
                if (!IsHexDigit(characters, index + 1))
                {
                    return SqlValue.Null;
                }

                bytes.Add((byte)((HexValue(characters[index]) << 4) | HexValue(characters[index + 1])));
                index += 2;
            }
            else if (ignored.Contains(characters[index]))
            {
                index++;
            }
            else
            {
                return SqlValue.Null;
            }
        }

        return SqlValue.FromBlob([.. bytes]);
    }

    private static bool IsHexDigit(Rune[] characters, int index) =>
        index < characters.Length && characters[index].IsAscii && char.IsAsciiHexDigit((char)characters[index].Value);

    private static int HexValue(Rune digit) => Convert.ToInt32(digit.ToString(), 16);
}
