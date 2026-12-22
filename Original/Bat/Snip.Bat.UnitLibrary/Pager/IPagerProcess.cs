namespace Snip.Bat.Pager;

/// <summary>A running pager. Disposing it closes its standard input and waits until it ends.</summary>
internal interface IPagerProcess : IDisposable
{
    /// <summary>Gets the pager's standard input. A write or flush throws <see cref="IOException"/> once the pager has quit.</summary>
    TextWriter Input { get; }
}
