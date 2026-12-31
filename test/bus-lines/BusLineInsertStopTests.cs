using GdUnit4;
using System.Collections.Generic;
using static GdUnit4.Assertions;
using BusRouting.BusLines;
using BusRouting.Road;


namespace BusRouting.Test;

[TestSuite]
[RequireGodotRuntime]
public class BusLineInsertStopTests
{
    [TestCase]
    public void InsertNodeBetweenInPath_ForwardOrder_InsertsStopBetweenNodes()
    {
        RoadNode nodeA = AutoFree(new RoadNode());
        RoadNode nodeB = AutoFree(new RoadNode());
        RoadNode nodeC = AutoFree(new RoadNode());
        RoadNode newStop = AutoFree(new RoadNode());

        List<RoadNode> result = BusLine.InsertNodeBetweenInPath([nodeA, nodeB, nodeC], nodeA, nodeB, newStop);

        AssertInt(result.Count).IsEqual(4);
        AssertObject(result[0]).IsSame(nodeA);
        AssertObject(result[1]).IsSame(newStop);
        AssertObject(result[2]).IsSame(nodeB);
        AssertObject(result[3]).IsSame(nodeC);
    }

    [TestCase]
    public void InsertNodeBetweenInPath_ReverseOrder_InsertsStopBetweenNodes()
    {
        RoadNode nodeA = AutoFree(new RoadNode());
        RoadNode nodeB = AutoFree(new RoadNode());
        RoadNode newStop = AutoFree(new RoadNode());

        List<RoadNode> result = BusLine.InsertNodeBetweenInPath([nodeB, nodeA], nodeA, nodeB, newStop);

        AssertInt(result.Count).IsEqual(3);
        AssertObject(result[0]).IsSame(nodeB);
        AssertObject(result[1]).IsSame(newStop);
        AssertObject(result[2]).IsSame(nodeA);
    }

    [TestCase]
    public void InsertNodeBetweenInPath_WhenEdgeNotInPath_LeavesPathUnchanged()
    {
        RoadNode nodeA = AutoFree(new RoadNode());
        RoadNode nodeB = AutoFree(new RoadNode());
        RoadNode nodeC = AutoFree(new RoadNode());
        RoadNode newStop = AutoFree(new RoadNode());

        List<RoadNode> result = BusLine.InsertNodeBetweenInPath([nodeA, nodeC], nodeA, nodeB, newStop);

        AssertInt(result.Count).IsEqual(2);
        AssertObject(result[0]).IsSame(nodeA);
        AssertObject(result[1]).IsSame(nodeC);
    }
}
