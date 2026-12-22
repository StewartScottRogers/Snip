namespace Snip.Fzf.Render.Sections;

/// <summary>What the info line says about tracking.</summary>
public enum FzfTrackIndicator
{
    /// <summary>Nothing: tracking is off.</summary>
    None,

    /// <summary><c>+T</c>: <c>--track</c> or <c>toggle-track</c> is on.</summary>
    Global,

    /// <summary><c>+t</c>: <c>track-current</c> follows one item.</summary>
    Current,
}
