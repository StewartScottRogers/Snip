using Snip.Eza.Code;
using Snip.Eza.Metadata;
using Snip.Eza.Metadata.Reading;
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
/// <c>-aa</c> exits 3, as do an invalid <c>COLUMNS</c>, with <c>-l -G</c> an invalid <c>EZA_GRID_ROWS</c> and with icons asked
/// for an invalid <c>EZA_ICON_SPACING</c> (the messages are Snip's own, ADR-0275); <c>-b</c> wins over <c>-B</c>, and <c>-l -G</c> over <c>-T</c>.
/// </summary>
/// <param name="host">The environment, terminal and platform.</param>
/// <param name="outputIsTerminal">Whether standard output is a terminal.</param>
/// <param name="terminalWidth">The terminal's width, or <see langword="null"/>.</param>
internal sealed class EzaSettingsBuilder(EzaHost host, bool outputIsTerminal, ulong? terminalWidth)
{
    // Measured: -G fits its grid to this many columns when no width is known.
    private const ulong DefaultGridWidth = 80;

    /// <summary>Builds the settings.</summary>
    /// <param name="options">The parsed options.</param>
    /// <returns>The settings, or the error.</returns>
    public EzaSettingsResult Build(EzaOptions options)
    {
        GridWidthResolution width = WidthFor(options);
        GridRowsResolution rows = GridRowsFor(options);
        string? error = width.ErrorMessage ?? rows.ErrorMessage ?? TreeError(options);
        if (error is not null)
        {
            return EzaSettingsResult.Refuse(error);
        }

        DisplayWhen icons = EzaOptionValues.When(options.Icons, options.Environment.IconsAuto is null ? DisplayWhen.Never : DisplayWhen.Auto);
        IconSpacingResolution spacing = IconSpacingFor(icons, options.Environment.IconSpacing);
        return spacing.Error is not null
            ? EzaSettingsResult.Refuse(spacing.Error + "\n")
            : new EzaSettingsResult(Settings(options, Names(options, icons, spacing.Spaces), width.Width, rows.Minimum), null, 0);
    }

    // Measured: -w 0 stands for no -w, but COLUMNS is still not read.
    private GridWidthResolution WidthFor(EzaOptions options)
    {
        GridWidthResolution known = options.Width is 0
            ? new GridWidthResolution(terminalWidth, null)
            : GridWidth.Resolve(options.Width, options.Environment.Columns, terminalWidth);
        return known.Width is null && options.Grid && !options.Long ? known with { Width = DefaultGridWidth } : known;
    }

    // Measured: -l -G lists directories as it does without -T, whatever the width.
    private static bool DrawsTree(EzaOptions options) => options.Tree && !(options.Long && options.Grid);

    private static string? TreeError(EzaOptions options) =>
        options.Tree && options.All >= 2 ? "eza: --tree cannot draw . and .., which --all given twice asks for\n" : null;

    // Measured: the variable is read for -l -G whatever else is given, but --code wins over it.
    private GridRowsResolution GridRowsFor(EzaOptions options)
    {
        bool isRead = options.Long && options.Grid && options.Code is null;
        return GridRows.Resolve(VariableName("GRID_ROWS"), isRead ? options.Environment.GridRows : null);
    }

    // Measured: eza reads EZA_ICON_SPACING only when icons are asked for (always or auto).
    private IconSpacingResolution IconSpacingFor(DisplayWhen icons, string? value) =>
        icons == DisplayWhen.Never ? new IconSpacingResolution(1, null) : IconSpacing.Resolve(VariableName("ICON_SPACING"), value);

    // The variable the value came from: the EXA_ one is read when the EZA_ one is unset.
    private string VariableName(string name) =>
        host.ReadEnvironmentVariable($"EZA_{name}") is null ? $"EXA_{name}" : $"EZA_{name}";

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

    private EzaSettings Settings(EzaOptions options, NameSettings names, ulong? width, ulong minimumGridRows)
    {
        // Measured: --mounts and --extended show in the long and tree views, but not in the grid -l -G makes of a known width.
        bool showsDetails = options.Long || options.Tree;
        return new EzaSettings(Render(options, names, width) with { MinimumGridRows = minimumGridRows }, Filter(options), Sort(options))
        {
            CodeTable = EzaOptionValues.Code(options.Code),
            CodeColumns = options.Long ? EzaOptionValues.Code(options.Loc) : null,
            GitRepositoryStates = options.GitRepos,
            Tree = DrawsTree(options),
            Recurse = options.Recurse,
            Level = LevelOf(options),
            FollowSymlinks = options.FollowSymlinks,
            StdinSeparator = options.Environment.StdinSeparator ?? "\n",
            Dereference = options.Dereference,
            TotalSize = options.TotalSize,
            ShowsMounts = options.Mounts && showsDetails,
            ShowsExtendedAttributes = options.Extended && showsDetails,
            ReadsExtendedAttributes = options.Long || (options.Extended && options.Tree),
        };
    }

    private static int? LevelOf(EzaOptions options) => options.Level is ulong level ? (int)Math.Min(level, int.MaxValue) : null;

    private RenderSettings Render(EzaOptions options, NameSettings names, ulong? width)
    {
        ColourScheme? colours = Colours(options);
        RunningUser user = options.Long && colours is not null ? host.ReadRunningUser() : RunningUser.Unknown;
        return new RenderSettings(Layout(options), names)
        {
            Direction = options.Across ? GridDirection.Across : GridDirection.Down,
            LongGrid = options.Long && options.Grid,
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
            CurrentUserId = user.UserId,
            CurrentGroupIds = user.GroupIds,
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
        // Measured: in a tree -f leaves out the FILEs that are directories, and nothing below those that are left; -D with -f leaves out nothing.
        OnlyDirectories = options.OnlyDirs || (options.OnlyFiles && DrawsTree(options)),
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
