namespace Snip.Bat.Pager;

/// <summary>When bat pages what it prints (its <c>PagingMode</c>, src/paging.rs).</summary>
internal enum BatPagingMode
{
    /// <summary>Nothing is paged.</summary>
    Never,

    /// <summary>Paged, with less told to quit when everything fits on one screen (<c>-F</c>): how bat pages its help.</summary>
    QuitIfOneScreen,

    /// <summary>Always paged (<c>--paging=always</c>).</summary>
    Always,
}
