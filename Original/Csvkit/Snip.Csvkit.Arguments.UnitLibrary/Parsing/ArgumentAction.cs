namespace Snip.Csvkit.Arguments.Parsing;

/// <summary>What argparse does when an argument is met: its <c>action=</c>.</summary>
public enum ArgumentAction
{
    /// <summary><c>store</c>: keep the argument's value.</summary>
    Store,

    /// <summary><c>store_true</c>: keep <see langword="true"/>; the default is <see langword="false"/>.</summary>
    StoreTrue,

    /// <summary><c>store_false</c>: keep <see langword="false"/>; the default is <see langword="true"/>.</summary>
    StoreFalse,

    /// <summary><c>help</c>: print the help on standard output and exit 0.</summary>
    Help,

    /// <summary><c>version</c>: print the version text on standard output and exit 0.</summary>
    Version,

    /// <summary>
    /// <c>append</c> (<c>_AppendAction</c>, Lib/argparse.py): add the argument's value to a copy of the list held so far
    /// (none or the default), so each use adds one item and the default list is never changed.
    /// </summary>
    Append,
}
