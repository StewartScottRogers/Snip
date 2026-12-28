using System.Globalization;

namespace Snip.Conformance.Gdu;

/// <summary>The SGR reports a terminal sends of the mouse. Cells are counted from 0 here and from 1 in the reports.</summary>
/// <param name="Reports">The reports, one after another.</param>
internal sealed record MouseInput(string Reports)
{
    /// <summary>The left button pressed and let go.</summary>
    public static MouseInput Click(int column, int row) => new(Report(0, column, row, 'M') + Report(0, column, row, 'm'));

    /// <summary>The right button pressed and let go.</summary>
    public static MouseInput RightClick(int column, int row) => new(Report(2, column, row, 'M') + Report(2, column, row, 'm'));

    /// <summary>Two clicks at once.</summary>
    public static MouseInput DoubleClick(int column, int row) => new(Click(column, row).Reports + Click(column, row).Reports);

    /// <summary>One turn of the wheel up.</summary>
    public static MouseInput WheelUp(int column, int row) => new(Report(64, column, row, 'M'));

    /// <summary>One turn of the wheel down.</summary>
    public static MouseInput WheelDown(int column, int row) => new(Report(65, column, row, 'M'));

    private static string Report(int code, int column, int row, char end) =>
        string.Create(CultureInfo.InvariantCulture, $"\e[<{code};{column + 1};{row + 1}{end}");
}
