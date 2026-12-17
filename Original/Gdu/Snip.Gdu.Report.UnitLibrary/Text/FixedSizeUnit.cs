namespace Snip.Gdu.Report.Text;

/// <summary>The one unit every size is shown in, or none (gdu's <c>fixedUnit</c> setting; <c>-k</c> is kilo).</summary>
public enum FixedSizeUnit
{
    /// <summary>No fixed unit: each size takes the largest prefix it reaches.</summary>
    None,

    /// <summary>Every size in KiB, or kB under <c>--si</c>.</summary>
    Kilo,

    /// <summary>Every size in MiB, or MB under <c>--si</c>.</summary>
    Mega,

    /// <summary>Every size in GiB, or GB under <c>--si</c>.</summary>
    Giga,
}
