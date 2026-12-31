using GdUnit4;
using Godot;
using System.Collections.Generic;
using static GdUnit4.Assertions;
using BusRouting.BusLines;
using BusRouting.Levels;
using BusRouting.Road;



namespace BusRouting.Test;

[TestSuite]
[RequireGodotRuntime]
public class BusLineDetachVisualRefreshTests
{
    private readonly List<BusLine> _createdLines = [];

    [AfterTest]
    public void Cleanup()
    {
        foreach (BusLine line in _createdLines)
        {
            LevelState.AllBusLines.Remove(line);
        }
        _createdLines.Clear();
    }

    [TestCase]
    public void GivenThreeParallelLines_WhenMiddleLineIsDetached_ThenRemainingLinesCloseTheGap()
    {
        RoadNode nodeA = AutoFree(new RoadNode { GlobalPosition = new Vector2(0, 0) });
        RoadNode nodeB = AutoFree(new RoadNode { GlobalPosition = new Vector2(100, 0) });

        BusLine line1 = AutoFree(new BusLine(1, "Orange", Colors.Orange));
        BusLine line2 = AutoFree(new BusLine(2, "Blue", Colors.Blue));
        BusLine line3 = AutoFree(new BusLine(3, "Green", Colors.Green));
        _createdLines.AddRange([line1, line2, line3]);

        LevelState.AllBusLines.AddRange([line1, line2, line3]);
        line1.SetPath([nodeA, nodeB]);
        line2.SetPath([nodeA, nodeB]);
        line3.SetPath([nodeA, nodeB]);
        LevelState.RefreshAllBusLineVisuals();

        float spacing = line1.Visual.LineSpacing;
        float distanceBefore = line1.Visual.GetLine2D().Points[0].DistanceTo(line3.Visual.GetLine2D().Points[0]);
        AssertFloat(distanceBefore).IsEqualApprox(spacing * 2f, 0.01f);

        line2.Detach();

        float distanceAfter = line1.Visual.GetLine2D().Points[0].DistanceTo(line3.Visual.GetLine2D().Points[0]);
        AssertFloat(distanceAfter).IsEqualApprox(spacing, 0.01f);
    }
}
