namespace Snip.Fzf.Actions.Preview;

/// <summary>Whether the preview keeps to the end of its text as lines arrive (<c>follow</c>; fzf's <c>resumableState</c>).</summary>
public enum FzfPreviewFollowing
{
    /// <summary>It does not follow, and scrolling to the end does not start it.</summary>
    Off,

    /// <summary>It would follow, but was scrolled away from the end; scrolling back to the end resumes it.</summary>
    Paused,

    /// <summary>It follows.</summary>
    On,
}
