using System.Drawing;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Yearbar.Core.Tests;

[TestClass]
public sealed class WidgetPlacementTests
{
    private static readonly DisplayArea Primary = new("Main", new(0, 0, 1920, 1080), new(0, 0, 1920, 1040), true);
    private static readonly DisplayArea Secondary = new("Left", new(-1600, -200, 1600, 900), new(-1600, -200, 1600, 860), false);

    [TestMethod]
    public void RestoresLocationOnTheSavedMonitorWithNegativeCoordinates()
    {
        var bounds = new Rectangle(-670, 175, 360, 300);
        WidgetLocation location = WidgetPlacement.Capture(Secondary, bounds);
        DisplayArea display = WidgetPlacement.SelectDisplay([Primary, Secondary], location);

        Assert.AreEqual(Secondary, display);
        Assert.AreEqual(bounds.Location, WidgetPlacement.Restore(display, bounds.Size, location, nearTaskbar: false, gap: 12));
    }

    [TestMethod]
    [DataRow(510, 450, -895, 300)]
    [DataRow(680, 600, -980, 150)]
    public void AccountsForChangedWorkAreaAndWidgetPixelSize(int width, int height, int expectedX, int expectedY)
    {
        var updatedDisplay = Secondary with { Bounds = new(-1280, 0, 1280, 800), WorkArea = new(-1280, 0, 1280, 750) };
        var location = new WidgetLocation(Secondary.Name, 0.5, 1);

        Assert.AreEqual(new Point(expectedX, expectedY),
            WidgetPlacement.Restore(updatedDisplay, new Size(width, height), location, nearTaskbar: false, gap: 18));
    }

    [TestMethod]
    public void CentersOnPrimaryWhenSavedMonitorIsDisconnected()
    {
        var location = new WidgetLocation(Secondary.Name, 0, 1);
        DisplayArea display = WidgetPlacement.SelectDisplay([Primary], location);

        Assert.AreEqual(Primary, display);
        Assert.AreEqual(new Point(790, 370),
            WidgetPlacement.Restore(display, new Size(340, 300), location, nearTaskbar: false, gap: 12));
    }

    [TestMethod]
    public void ClampsSavedPositionAfterDraggingBeyondTheWorkArea()
    {
        WidgetLocation location = WidgetPlacement.Capture(Primary, new Rectangle(-100, 2000, 340, 300));

        Assert.AreEqual(new WidgetLocation(Primary.Name, 0, 1), location);
        Assert.AreEqual(Point.Empty,
            WidgetPlacement.Restore(Primary, new Size(2200, 1600), location, nearTaskbar: false, gap: 12));
    }

    [TestMethod]
    [DataRow(0, 0, 1920, 1040, 1568, 728)]
    [DataRow(0, 40, 1920, 1040, 1568, 52)]
    [DataRow(40, 0, 1880, 1080, 52, 768)]
    [DataRow(0, 0, 1880, 1080, 1528, 768)]
    [DataRow(0, 0, 1920, 1080, 1568, 768)]
    public void PositionsInsideWorkAreaBesideTheReservedEdge(int x, int y, int width, int height, int expectedX, int expectedY)
    {
        var display = Primary with { WorkArea = new Rectangle(x, y, width, height) };
        var location = new WidgetLocation(Primary.Name, 0, 0);

        Assert.AreEqual(new Point(expectedX, expectedY),
            WidgetPlacement.Restore(display, new Size(340, 300), location, nearTaskbar: true, gap: 12));
    }

    [TestMethod]
    [DataRow(0, 0, 1920, 1040, 4, 1000)]
    [DataRow(0, 40, 1920, 1040, 4, 44)]
    [DataRow(40, 0, 1880, 1080, 44, 4)]
    [DataRow(0, 0, 1880, 1080, 1606, 4)]
    [DataRow(0, 0, 1920, 1080, 4, 1040)]
    public void AnchorsCompactStripAtStartOfTaskbarEdge(int x, int y, int width, int height, int expectedX, int expectedY)
    {
        var display = Primary with { WorkArea = new Rectangle(x, y, width, height) };
        var position = WidgetPlacement.Restore(display, new Size(270, 36), null, nearTaskbar: false, gap: 4, atTaskbarStart: true);
        Assert.AreEqual(new Point(expectedX, expectedY), position);
    }

    [TestMethod]
    public void FitsCompactStripOnASecondaryMonitorWithNegativeCoordinates()
    {
        var size = new Size(540, 72);
        var position = WidgetPlacement.Restore(Secondary, size, null, nearTaskbar: false, gap: 8, atTaskbarStart: true);
        Assert.AreEqual(new Point(-1592, 580), position);
        Assert.IsTrue(Secondary.WorkArea.Contains(new Rectangle(position, size)));
    }
}
