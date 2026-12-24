namespace Snip.Miller.Dsl.Functions.SystemFunctions;

/// <summary>
/// Miller's <c>hostname</c>, <c>os</c>, <c>version</c> and <c>next</c>, ported from
/// <c>pkg/bifs/system.go</c>. <c>next</c> reads a record only in <c>mlr script</c> mode; in a
/// <c>put</c> or <c>filter</c> program mlr 6.24.0 gives <c>(error)</c>, so that is what it gives here.
/// </summary>
internal static class SystemInformationFunctions
{
    /// <summary>The version <c>version()</c> gives: the pinned Miller release snip ports.</summary>
    public const string MillerVersion = "6.24.0";

    /// <summary>Adds the four functions to <paramref name="registry"/>.</summary>
    /// <param name="registry">The registry to add to.</param>
    public static void Register(MillerFunctionRegistry registry)
    {
        registry.Register("hostname", HostName);
        registry.Register("os", call => MillerValue.FromString(call.Context.SystemRunner.OperatingSystemName));
        registry.Register("version", _ => MillerValue.FromString(MillerVersion));
        registry.Register("next", _ => MillerError.Because("next() is only available in mlr script mode"));
    }

    private static MillerValue HostName(MillerFunctionCall call)
    {
        string? hostName = call.Context.SystemRunner.HostName;
        return hostName is null ? MillerError.Because("could not retrieve system hostname") : MillerValue.FromString(hostName);
    }
}
