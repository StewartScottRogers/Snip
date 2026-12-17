namespace Snip.Bat.Options;

/// <summary>What parsing bat's arguments gave: the options, the cache subcommand's options, or an error.</summary>
public sealed class BatOptionsParseResult
{
    private BatOptionsParseResult(BatOptions? options, BatCacheOptions? cache, string? errorMessage, int exitCode)
    {
        Options = options;
        Cache = cache;
        ErrorMessage = errorMessage;
        ExitCode = exitCode;
    }

    /// <summary>Gets the options for a run of bat itself, or null for <c>bat cache</c> or an error.</summary>
    public BatOptions? Options { get; }

    /// <summary>Gets the options for <c>bat cache</c>, or null.</summary>
    public BatCacheOptions? Cache { get; }

    /// <summary>Gets the exact bytes bat writes to standard error for the error, or null on success.</summary>
    public string? ErrorMessage { get; }

    /// <summary>Gets bat's exit code for the error (2 for a command-line error, 1 for an unreadable config), or 0.</summary>
    public int ExitCode { get; }

    internal static BatOptionsParseResult ForOptions(BatOptions options) => new(options, null, null, 0);

    internal static BatOptionsParseResult ForCache(BatCacheOptions cache) => new(null, cache, null, 0);

    internal static BatOptionsParseResult ForError(string errorMessage, int exitCode) => new(null, null, errorMessage, exitCode);
}
