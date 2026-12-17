namespace Snip.Ripgrep.Options.FileTypes;

/// <summary>What the <c>-t</c> and <c>-T</c> selections say about one path.</summary>
public enum FileTypeVerdict
{
    /// <summary>The selections say nothing: no selection was made, the path is a directory, or only <c>-T</c> types were given and none matched.</summary>
    NoOpinion,

    /// <summary>The last selection matching the file name is a <c>-t</c> type: search the file.</summary>
    Selected,

    /// <summary>The last selection matching is a <c>-T</c> type, or <c>-t</c> types were given and none matched: skip the file.</summary>
    Rejected,
}
