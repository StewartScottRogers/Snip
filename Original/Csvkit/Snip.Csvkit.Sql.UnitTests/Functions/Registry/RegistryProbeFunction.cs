using System.Runtime.CompilerServices;
using Snip.Csvkit.Sql.Functions.Registry;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.UnitTests.Functions.Registry;

/// <summary>
/// A scalar function in its own file that adds itself to <see cref="SqlFunctionRegistry.BuiltIn"/> the way every
/// built-in function does, so a test can show it is found without editing any central list.
/// </summary>
internal sealed class RegistryProbeFunction : IScalarFunction
{
    public string Name => "snip_registry_probe";

    public int ArgumentCount => 1;

    public SqlValue Invoke(IReadOnlyList<SqlValue> arguments) => arguments[0];

    [ModuleInitializer]
    internal static void Register() => SqlFunctionRegistry.BuiltIn.Add(new RegistryProbeFunction());
}
