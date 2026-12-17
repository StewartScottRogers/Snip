namespace Snip.Duff;

/// <summary>Which symbolic links duff follows: its <c>-P</c>, <c>-H</c> and <c>-L</c> (duff.h <c>SymlinkMode</c>).</summary>
internal enum DuffSymlinkMode
{
    /// <summary><c>-P</c>, the default: follow none.</summary>
    None,

    /// <summary><c>-H</c>: follow links named on the command line or read from stdin.</summary>
    Arguments,

    /// <summary><c>-L</c>: follow every link.</summary>
    All,
}
