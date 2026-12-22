using Snip.Command.Abstractions;
using Snip.Gdu.Options;

namespace Snip.Gdu;

/// <summary>
/// The gdu options <c>snip disk</c> refuses for good, because each needs a socket or a download and
/// Snip never touches the network (ADR-0188). Each answers exit 2 at the point gdu would act on it.
/// </summary>
internal static class GduRefusedOptions
{
    /// <summary>The option gdu acts on before it reads anything, <c>--self-update</c>, or null when it is not set.</summary>
    /// <param name="options">The parsed options.</param>
    public static string? AtStart(GduOptions options) => options.SelfUpdate ? "--self-update" : null;

    /// <summary>The first set option gdu acts on once the options are checked, <c>--web</c> or <c>--enable-profiling</c>, or null.</summary>
    /// <param name="options">The parsed options.</param>
    public static string? BeforeTheScan(GduOptions options)
    {
        if (options.Web)
        {
            return "--web";
        }

        return options.EnableProfiling ? "--enable-profiling" : null;
    }

    /// <summary>Writes the refusal of <paramref name="option"/> to standard error.</summary>
    /// <param name="option">The refused option, as typed on the command line.</param>
    /// <param name="invocation">The run's streams.</param>
    /// <returns><see cref="SnipExitCodes.UsageError"/>.</returns>
    public static int Report(string option, SnipInvocation invocation)
    {
        invocation.Error.WriteLine($"snip disk: {option} is not supported, by design: Snip never touches the network.");
        return SnipExitCodes.UsageError;
    }
}
