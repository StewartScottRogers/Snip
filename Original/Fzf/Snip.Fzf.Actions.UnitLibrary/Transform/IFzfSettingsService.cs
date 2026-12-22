namespace Snip.Fzf.Actions.Transform;

/// <summary>
/// The settings fzf's <c>change-*</c>, <c>transform-*</c> and <c>bg-transform-*</c> actions change at run time. The
/// finder keeps them, starting from the options, draws what a set property shows, and provides itself in the
/// <see cref="Registry.FzfActionContext"/>. The multi-select limit is
/// <see cref="Session.Selection.FzfSelection.ChangeMulti"/>'s.
/// </summary>
public interface IFzfSettingsService
{
    /// <summary>Gets or sets the prompt (<c>--prompt</c>).</summary>
    string Prompt { get; set; }

    /// <summary>Gets or sets the header's lines (<c>--header</c>), empty for none. Setting it also forgets the last header click (<c>FZF_CLICK_HEADER_*</c>).</summary>
    IReadOnlyList<string> Header { get; set; }

    /// <summary>Gets or sets the footer's lines (<c>--footer</c>), empty for none. Setting it also forgets the last footer click (<c>FZF_CLICK_FOOTER_*</c>).</summary>
    IReadOnlyList<string> Footer { get; set; }

    /// <summary>Gets or sets how many input lines are header lines (<c>--header-lines</c>). The cursor stays on its item.</summary>
    int HeaderLines { get; set; }

    /// <summary>Gets or sets the text shown while the query is empty (<c>--ghost</c>).</summary>
    string Ghost { get; set; }

    /// <summary>Gets or sets the pointer (<c>--pointer</c>), at most two columns wide.</summary>
    string Pointer { get; set; }

    /// <summary>Gets or sets the command whose output is the info line (<c>--info-command</c>), empty for none. It runs again only when it changes.</summary>
    string InfoCommand { get; set; }

    /// <summary>Gets or sets the fields searched (<c>--nth</c>), empty for every field. The actions set it as <c>FZF_NTH</c> spells it: <c>1..</c> becomes <c>..</c>.</summary>
    string Nth { get; set; }

    /// <summary>Gets the <c>--nth</c> the finder started with, which an empty value restores; empty when not given.</summary>
    string InitialNth { get; }

    /// <summary>Gets or sets the fields or template shown (<c>--with-nth</c>). Marks on items the query no longer matches are dropped after it changes.</summary>
    string WithNth { get; set; }

    /// <summary>Gets the <c>--with-nth</c> the finder started with, which an empty value restores; empty when not given, and then <see cref="WithNth"/> cannot be changed.</summary>
    string InitialWithNth { get; }

    /// <summary>Gets or sets the outer border's label (<c>--border-label</c>); like every label, only its first line is drawn.</summary>
    string BorderLabel { get; set; }

    /// <summary>Gets or sets the list section's label (<c>--list-label</c>).</summary>
    string ListLabel { get; set; }

    /// <summary>Gets or sets the input section's label (<c>--input-label</c>).</summary>
    string InputLabel { get; set; }

    /// <summary>Gets or sets the header section's label (<c>--header-label</c>).</summary>
    string HeaderLabel { get; set; }

    /// <summary>Gets or sets the footer section's label (<c>--footer-label</c>).</summary>
    string FooterLabel { get; set; }

    /// <summary>Gets or sets the preview window's label (<c>--preview-label</c>).</summary>
    string PreviewLabel { get; set; }
}
