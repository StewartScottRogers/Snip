using Snip.Eza.Code;
using Snip.Eza.Metadata;
using Snip.Eza.Options;
using Snip.Eza.Render;
using Snip.Eza.Render.Colours.Environment;
using Snip.Eza.Render.Colours.Scale;
using Snip.Eza.Render.Colours.Theme;
using Snip.Eza.Render.Grid;
using Snip.Eza.Render.Long;
using Snip.Eza.Render.Names;
using Snip.Eza.Render.Rendering;
using Snip.Eza.Sorting;

namespace Snip.Eza.Settings;

/// <summary>
/// Reads eza's parsed options and environment into <see cref="EzaSettings"/>. Measured on eza 0.23.5: <c>-T</c> with
/// <c>-aa</c> exits 3 (<c>eza: Option --tree is useless given --all --all</c>), as do an invalid <c>COLUMNS</c> and, with
/// icons asked for, an invalid <c>EZA_ICON_SPACING</c>; <c>-b</c> wins over <c>-B</c>.
/// </summary>
/// <param name="host">The environment, terminal and platform.</param>
/// <param name="outputIsTerminal">Whether standard output is a terminal.</param>
/// <param name="terminalWidth">The terminal's width, or <see langword="null"/>.</param>
internal sealed class EzaSettingsBuilder(EzaHost host, bool outputIsTerminal, ulong? terminalWidth)
{
    /// <summary>Builds the settings.</summary>
    /// <param name="options">The parsed options.</param>
    /// <returns>The settings, or eza's error.</returns>
    public EzaSettingsResult Build(EzaOptions options)
    {
        if (options.Tree && options.All >= 2)
        {
            return EzaSettingsResult.Refuse("eza: Option --tree is useless given --all --all\n");
        }

        GridWidthResolution width = GridWidth.Resolve(options.Width, options.Environment.Columns, terminalWidth);
        if (width.ErrorMessage is not null)
        {
            return EzaSettingsResult.Refuse(width.ErrorMessage);
        }

        DisplayWhen icons = EzaOptionValues.When(options.Icons, options.Environment.IconsAuto is null ? DisplayWhen.Never : DisplayWhen.Auto);
        IconSpacingResolution spacing = IconSpacingFor(icons, options.Environment.IconSpacing);
        return spacing.Error is not null
            ? EzaSettingsResult.Refuse(spacing.Error + "\n")
            : new EzaSettingsResult(Settings(options, Names(options, icons, spacing.Spaces), width.Width), null, 0);
    }

    // Measured: eza reads EZA_ICON_SPACING only when icons are asked for (always or auto).
    private static IconSpacingResolution IconSpacingFor(DisplayWhen icons, string? variable) =>
        icons == DisplayWhen.Never ? new IconSpacingResolution(1, null) : IconSpacing.Resolve(variable);

    private NameSettings Names(EzaOptions options, DisplayWhen icons, uint iconSpacing) => new(
        DisplayWhenChoice.IsShown(icons, outputIsTerminal),
        iconSpacing,
        DisplayWhenChoice.IsShown(EzaOptionValues.When(options.Classify, DisplayWhen.Never), outputIsTerminal),
        !options.NoQuotes,
        DisplayWhenChoice.IsShown(EzaOptionValues.When(options.Hyperlink, DisplayWhen.Never), outputIsTerminal),
        EzaOptionValues.Absolute(options.Absolute))
    {
        ShortNix = options.ShortNix,
    };

    private EzaSettings Settings(EzaOptions options, NameSettings names, ulong? width)
    {
        bool showsDetails = ShowsDetails(options, width);
        return new EzaSettings(Render(options, names, width), Filter(options), Sort(options))
        {
            CodeTable = EzaOptionValues.Code(options.Code),
            CodeColumns = options.Long ? EzaOptionValues.Code(options.Loc) : null,
            GitRepositoryStates = options.GitRepos,
            Tree = options.Tree,
            Recurse = options.Recurse,
            Level = options.Level is ulong level ? (int)Math.Min(level, int.MaxValue) : null,
            FollowSymlinks = options.FollowSymlinks,
            StdinSeparator = options.Environment.StdinSeparator ?? "\n",
            Dereference = options.Dereference,
            TotalSize = options.TotalSize,
            ShowsMounts = options.Mounts && showsDetails,
            ShowsExtendedAttributes = options.Extended && showsDetails,
            ReadsExtendedAttributes = options.Long || (options.Extended && showsDetails),
        };
    }

    // Measured: --mounts and --extended show in the long and tree views, but not in the grid -l -G makes of a known width.
    private static bool ShowsDetails(EzaOptions options, ulong? width) =>
        options.Long ? !options.Grid || width is null : options.Tree;

    private RenderSettings Render(EzaOptions options, NameSettings names, ulong? width)
    {
        ColourScheme? colours = Colours(options);
        return new RenderSettings(Layout(options), names)
        {
            Direction = options.Across ? GridDirection.Across : GridDirection.Down,
            LongGrid = options.Long && options.Grid && !options.Tree,
            Width = width,
            Colours = colours,
            Scale = Scale(options, colours),
            Columns = LongColumnSelection.Select(Columns(options), host.Windows),
            Header = options.Header,
            Windows = host.Windows,
            SizeFormat = SizeFormatOf(options),
            TimeStyle = TimeStyleOf(options.TimeStyle),
            NumericOwners = options.Numeric,
            SmartGroup = options.SmartGroup,
        };
    }

    private static EntryLayout Layout(EzaOptions options)
    {
        if (options.Long)
        {
            return EntryLayout.Long;
        }

        return options.OneLine || options.Tree ? EntryLayout.OneLine : EntryLayout.Grid;
    }

    private ColourScheme? Colours(EzaOptions options) =>
        ColourChoice.ShouldColour(EzaOptionValues.Colour(options.Color), options.Environment.NoColor, outputIsTerminal)
            ? ColourScheme.Create(options.Environment.LsColors, options.Environment.EzaColors, null)
            : null;

    private static ColourScale? Scale(EzaOptions options, ColourScheme? colours) =>
        options.ColorScale is { } fields && colours is not null
            ? new ColourScale(
                EzaOptionValues.Scale(fields),
                EzaOptionValues.ScaleMode(options.ColorScaleMode),
                MinimumLuminance.FromVariable(options.Environment.MinLuminance),
                colours)
            : null;

    private static LongColumnChoice Columns(EzaOptions options) => WithCode(EzaOptionValues.Code(options.Loc), new LongColumnChoice
    {
        Inode = options.Inode,
        Octal = options.OctalPermissions,
        Permissions = !options.NoPermissions,
        Links = options.Links,
        Size = !options.NoFilesize,
        Blocks = options.Blocksize,
        User = !options.NoUser,
        Group = options.Group,
        Flags = options.Flags,
        SecurityContext = options.Context,
        Times = Times(options),
        Git = options.Git && ShowsGit(options),
        GitRepo = (options.GitRepos || options.GitReposNoStatus) && ShowsGit(options),
    });

    // Measured: EZA_OVERRIDE_GIT set to anything, empty included, does what --no-git does; neither stops --git-ignore.
    private static bool ShowsGit(EzaOptions options) => !options.NoGit && options.Environment.OverrideGit is null;

    private static LongColumnChoice WithCode(CodeMode? mode, LongColumnChoice columns) => columns with
    {
        Language = mode is not null,
        CodeLines = mode is CodeMode.Lines or CodeMode.Both,
        CodePercent = mode is CodeMode.Percent or CodeMode.Both,
    };

    private static IReadOnlyCollection<TimeField> Times(EzaOptions options)
    {
        if (options.NoTime)
        {
            return [];
        }

        if (options.Time is { } field)
        {
            return [EzaOptionValues.Time(field)];
        }

        (bool Given, TimeField Field)[] switches =
        [
            (options.Modified, TimeField.Modified),
            (options.Changed, TimeField.Changed),
            (options.Created, TimeField.Created),
            (options.Accessed, TimeField.Accessed),
        ];
        TimeField[] chosen = [.. switches.Where(entry => entry.Given).Select(entry => entry.Field)];
        return chosen.Length == 0 ? [TimeField.Modified] : chosen;
    }

    private static SizeFormat SizeFormatOf(EzaOptions options)
    {
        if (options.Binary)
        {
            return SizeFormat.Binary;
        }

        return options.Bytes ? SizeFormat.Bytes : SizeFormat.Decimal;
    }

    // Snip.Eza.Options has already refused a style eza does not take.
    private static TimeStyle TimeStyleOf(string? value)
    {
        TimeStyle.TryParse(value ?? "default", out TimeStyle? style);
        return style!;
    }

    private static EzaFilterOptions Filter(EzaOptions options) => new()
    {
        DotFiles = DotFilesOf(options),
        TreatDirectoriesAsFiles = options.TreatDirsAsFiles,
        OnlyDirectories = options.OnlyDirs,
        OnlyFiles = options.OnlyFiles,
        ShowSymlinks = options.ShowSymlinks,
        NoSymlinks = options.NoSymlinks,
        GitIgnore = options.GitIgnore,
        IgnoreGlobs = options.IgnoreGlob is { } globs ? IgnoreGlob.ParseList(globs) : [],
    };

    private static DotFileVisibility DotFilesOf(EzaOptions options)
    {
        if (options.All >= 2)
        {
            return DotFileVisibility.ShowWithDotAndDotDot;
        }

        return options.All == 1 || options.AlmostAll ? DotFileVisibility.Show : DotFileVisibility.Hide;
    }

    private static EzaSortOptions Sort(EzaOptions options) => new()
    {
        Field = EzaOptionValues.Sort(options.Sort),
        Reverse = options.Reverse,
        Grouping = GroupingOf(options),
    };

    private static DirectoryGrouping GroupingOf(EzaOptions options)
    {
        if (options.GroupDirectoriesFirst)
        {
            return DirectoryGrouping.First;
        }

        return options.GroupDirectoriesLast ? DirectoryGrouping.Last : DirectoryGrouping.None;
    }
}
