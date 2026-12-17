namespace Snip.Bat.Options;

/// <summary>How --show-all draws non-printable characters, the value of --nonprintable-notation.</summary>
public enum BatNonprintableNotation
{
    /// <summary>Unicode control pictures such as ␊.</summary>
    Unicode,
    /// <summary>Caret notation such as ^J.</summary>
    Caret,
}
