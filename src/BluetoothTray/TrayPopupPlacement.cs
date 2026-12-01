using System.Drawing;

namespace BluetoothTray;

/// <summary>
/// Places the popup next to the tray click. All values are physical screen pixels,
/// which keeps the result correct when Windows display scaling is not 100%.
/// </summary>
public static class TrayPopupPlacement
{
    public static Point GetLocation(Point anchor, Rectangle workArea, Size popup)
    {
        var x = Math.Clamp(
            anchor.X - popup.Width,
            workArea.Left,
            Math.Max(workArea.Left, workArea.Right - popup.Width));
        var y = Math.Clamp(
            anchor.Y - popup.Height,
            workArea.Top,
            Math.Max(workArea.Top, workArea.Bottom - popup.Height));
        return new Point(x, y);
    }
}
