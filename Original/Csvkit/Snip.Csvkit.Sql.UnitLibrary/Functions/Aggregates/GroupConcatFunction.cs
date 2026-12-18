using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using Snip.Csvkit.Sql.Functions.Registry;

namespace Snip.Csvkit.Sql.Functions.Aggregates;

/// <summary>
/// <c>group_concat(X)</c> and <c>group_concat(X,Y)</c> (<c>lang_aggfunc.html</c>): see <see cref="SqlConcatenationFunction"/>.
/// </summary>
internal static class GroupConcatFunction
{
    [SuppressMessage("Usage", "CA2255", Justification = "ADR-0160: each function registers itself; no reflection, AOT-safe.")]
    [ModuleInitializer]
    internal static void Register()
    {
        SqlFunctionRegistry.BuiltIn.Add(new SqlConcatenationFunction("group_concat", 1));
        SqlFunctionRegistry.BuiltIn.Add(new SqlConcatenationFunction("group_concat", 2));
    }
}
