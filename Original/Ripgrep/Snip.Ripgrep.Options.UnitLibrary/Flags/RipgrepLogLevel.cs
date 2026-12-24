namespace Snip.Ripgrep.Options.Flags;

/// <summary>Which of ripgrep's log messages are printed on standard error.</summary>
public enum RipgrepLogLevel
{
    /// <summary>None, the default.</summary>
    None,

    /// <summary><c>--debug</c>: such as why each file is skipped.</summary>
    Debug,

    /// <summary><c>--trace</c>: those of <see cref="Debug"/> and more.</summary>
    Trace,
}
