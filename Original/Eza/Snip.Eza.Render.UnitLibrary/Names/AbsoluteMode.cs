namespace Snip.Eza.Render.Names;

/// <summary>The value of <c>--absolute</c>: which path eza prints in place of an entry's name.</summary>
public enum AbsoluteMode
{
    /// <summary>The name as eza lists it (<c>off</c>, and the option absent).</summary>
    Off,

    /// <summary>The absolute path, symbolic links kept (<c>on</c>).</summary>
    On,

    /// <summary>The absolute path with every symbolic link resolved (<c>follow</c>).</summary>
    Follow,
}
