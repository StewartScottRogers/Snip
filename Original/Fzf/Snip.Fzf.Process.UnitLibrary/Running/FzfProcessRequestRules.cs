namespace Snip.Fzf.Process.Running;

/// <summary>The checks every <see cref="IFzfProcessRunner"/> makes of a request before it runs it.</summary>
internal static class FzfProcessRequestRules
{
    /// <summary>Throws when <paramref name="request"/> is null or asks for something no runner can do.</summary>
    /// <param name="request">The request.</param>
    public static void ThrowIfInvalid(FzfProcessRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.StandardOutput == FzfOutputMode.Stream && request.StandardOutputReader is null)
        {
            throw new ArgumentException("A streamed standard output needs a StandardOutputReader.", nameof(request));
        }

        if (request.StandardOutput == FzfOutputMode.MergeIntoStandardOutput)
        {
            throw new ArgumentException("Only standard error can be merged into standard output.", nameof(request));
        }

        if (request.StandardError == FzfOutputMode.Stream)
        {
            throw new ArgumentException("Only standard output can be streamed.", nameof(request));
        }
    }
}
