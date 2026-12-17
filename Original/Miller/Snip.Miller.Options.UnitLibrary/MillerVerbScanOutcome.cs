namespace Snip.Miller.Options;

/// <summary>What happened when a verb measured its own arguments.</summary>
public enum MillerVerbScanOutcome
{
    /// <summary>The verb took its arguments; <see cref="MillerVerbScan.End"/> is the index after them.</summary>
    Consumed,

    /// <summary>No verb has that name.</summary>
    NotFound,

    /// <summary>The verb rejected its arguments; <see cref="MillerVerbScan.ErrorMessage"/> says why.</summary>
    Failed,

    /// <summary>The verb printed its own help or usage and asks to exit with <see cref="MillerVerbScan.ExitCode"/>.</summary>
    Exited,
}
