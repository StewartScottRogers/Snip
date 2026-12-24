namespace Snip.Miller.Dsl.Functions.SystemFunctions;

/// <summary>Calls a system function through the registry with scripted seams.</summary>
internal sealed class SystemCalls(ScriptedSystemRunner runner)
{
    private static readonly MillerFunctionRegistry Registry = MillerFunctionRegistrars.CreateRegistry();

    public SystemCalls()
        : this(new ScriptedSystemRunner())
    {
    }

    public ScriptedSystemRunner Runner { get; } = runner;

    public ScriptedFileStatusReader FileStatusReader { get; } = new();

    public MillerValue Call(string name, params MillerValue[] arguments)
    {
        MillerFunctionContext context = new(TimeProvider.System, new FakeTimeZoneLookup(), this.Runner, this.FileStatusReader);
        return Registry.Resolve(name, arguments.Length).Implementation!(new MillerFunctionCall(name, arguments, context));
    }
}
