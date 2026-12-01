using System.Drawing;

namespace BluetoothTray.Tests;

public sealed class TrayPopupPlacementTests
{
    private static readonly Rectangle ScaledWorkArea = new(0, 0, 3840, 2088);

    [Fact]
    public void KeepsPopupOnScreenForBottomRightTrayClickAtHighDpi()
    {
        var popup = new Size(534, 219);

        var location = TrayPopupPlacement.GetLocation(new Point(3700, 2130), ScaledWorkArea, popup);

        Assert.Equal(new Point(3166, 1869), location);
        Assert.True(ScaledWorkArea.Contains(new Rectangle(location, popup)));
    }

    [Fact]
    public void ClampsToWorkAreaWhenTaskbarIsAtTopLeft()
    {
        var workArea = new Rectangle(0, 72, 3840, 2088);

        var location = TrayPopupPlacement.GetLocation(new Point(20, 30), workArea, new Size(534, 219));

        Assert.Equal(new Point(0, 72), location);
    }

    [Fact]
    public void PinsOversizedPopupToWorkAreaOrigin()
    {
        var location = TrayPopupPlacement.GetLocation(
            new Point(3700, 2130),
            new Rectangle(100, 50, 400, 300),
            new Size(534, 840));

        Assert.Equal(new Point(100, 50), location);
    }
}
