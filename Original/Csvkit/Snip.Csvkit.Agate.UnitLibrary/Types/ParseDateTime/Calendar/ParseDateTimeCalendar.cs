using Snip.Csvkit.Agate.Types.ParseDateTime.Constants;

namespace Snip.Csvkit.Agate.Types.ParseDateTime.Calendar;

/// <summary>
/// parsedatetime 2.6's <c>__init__.py</c> <c>Calendar</c>: routines that parse human-readable date
/// and time text. One partial class, one file per part; this one holds <c>__init__</c>,
/// <c>context</c> and <c>currentContext</c> (lines 247-295).
/// </summary>
public sealed partial class ParseDateTimeCalendar
{
    /// <summary><c>VERSION_FLAG_STYLE = 1</c>: <c>parse</c> returns the old integer flag.</summary>
    public const int VersionFlagStyle = 1;

    /// <summary><c>VERSION_CONTEXT_STYLE = 2</c>: <c>parse</c> returns a <c>pdtContext</c>.</summary>
    public const int VersionContextStyle = 2;

    /// <summary><c>_ctxStack</c>: the contexts of the parses under way, per thread.</summary>
    private readonly ParseDateTimeContextStack contextStack = new();

    /// <summary>
    /// <c>Calendar.__init__(constants=None, version=VERSION_FLAG_STYLE)</c>. A <see langword="null"/>
    /// <paramref name="constants"/> builds <c>Constants()</c>. The flag style's
    /// <c>pdt20DeprecationWarning</c>, a <c>DeprecationWarning</c> that CPython's default filters
    /// ignore outside <c>__main__</c>, prints nothing, so it is not raised.
    /// </summary>
    /// <param name="constants">The constants, or <see langword="null"/> for the defaults.</param>
    /// <param name="version"><see cref="VersionFlagStyle"/> or <see cref="VersionContextStyle"/>.</param>
    public ParseDateTimeCalendar(ParseDateTimeConstants? constants = null, int version = VersionFlagStyle)
    {
        Ptc = constants ?? new ParseDateTimeConstants();
        Version = version;
    }

    /// <summary>Gets <c>ptc</c>, the constants the calendar parses with.</summary>
    public ParseDateTimeConstants Ptc { get; }

    /// <summary>Gets <c>version</c>, the style <c>parse</c> returns its result in.</summary>
    public int Version { get; }

    /// <summary>
    /// Gets <c>currentContext</c>: the context on top of this thread's stack, raising
    /// <c>RuntimeError('context stack is empty')</c> outside <see cref="RunInContext{T}"/>.
    /// </summary>
    /// <exception cref="Csv.PythonException">A <c>RuntimeError</c> when no context is open.</exception>
    public ParseDateTimeContext CurrentContext => contextStack.Last();

    /// <summary>
    /// <c>with self.context() as ctx:</c> (the <c>@contextlib.contextmanager</c> <c>context</c>): pushes
    /// a new context, runs <paramref name="body"/> with it, pops it and, when an outer context is
    /// still open, adds its accuracy to the outer one. As in the generator, an exception from
    /// <paramref name="body"/> propagates without the pop.
    /// </summary>
    /// <typeparam name="T">What <paramref name="body"/> returns.</typeparam>
    /// <param name="body">The <c>with</c> block.</param>
    /// <returns>What <paramref name="body"/> returns.</returns>
    public T RunInContext<T>(Func<ParseDateTimeContext, T> body)
    {
        ParseDateTimeContext context = new();
        contextStack.Push(context);
        T result = body(context);
        ParseDateTimeContext popped = contextStack.Pop()!;
        if (!contextStack.IsEmpty())
        {
            CurrentContext.Update(popped);
        }

        return result;
    }
}
