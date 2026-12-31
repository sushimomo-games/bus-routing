using System.Collections.Generic;
using BusRouting.BusLines;
using BusRouting.BusStops;
using BusRouting.Commutes;
using BusRouting.UI.LevelHud.InformationPanel;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace BusRouting.Test;

[TestSuite]
[RequireGodotRuntime]
public class ItineraryDisplayModelTests
{
    [TestCase]
    public void BuildSteps_WhenCommuteIsNull_ReturnsEmptyList()
    {
        List<ItineraryStep> steps = ItineraryDisplayModel.BuildSteps(null);
        AssertInt(steps.Count).IsEqual(0);
    }

    [TestCase]
    public void FormatDuration_ClampsSubMinuteValuesToOneMinute()
    {
        AssertString(ItineraryDisplayModel.FormatDuration(0.1f)).IsEqual("1m");
        AssertString(ItineraryDisplayModel.FormatDuration(0f)).IsEqual("1m");
        AssertString(ItineraryDisplayModel.FormatDuration(2.4f)).IsEqual("2m");
        AssertString(ItineraryDisplayModel.FormatDuration(5.6f)).IsEqual("6m");
    }

    [TestCase]
    public void BuildSteps_SingleLineCommute_ProducesWalkRideWalkWithLineColor()
    {
        var origin = AutoFree(new Node2D { GlobalPosition = new Vector2(0, 0) });
        var stopA = AutoFree(new BusStop { GlobalPosition = new Vector2(20, 0) });
        var stopB = AutoFree(new BusStop { GlobalPosition = new Vector2(120, 0) });
        var destination = AutoFree(new Node2D { GlobalPosition = new Vector2(140, 0) });

        var blueLine = AutoFree(new BusLine
        {
            ColorName = "Blue",
            Color = Colors.CornflowerBlue,
            Path = [stopA, stopB]
        });

        var commute = new Commute([
            new WalkSegment(origin, stopA),
            new RideSegment(blueLine, stopA, stopB),
            new WalkSegment(stopB, destination)
        ]);

        List<ItineraryStep> steps = ItineraryDisplayModel.BuildSteps(commute);

        AssertInt(steps.Count).IsEqual(3);
        AssertThat(steps[0].Kind).IsEqual(ItineraryStepKind.Walk);
        AssertString(steps[0].Title).IsEqual("Walk to stop");

        AssertThat(steps[1].Kind).IsEqual(ItineraryStepKind.Ride);
        AssertString(steps[1].Title).IsEqual("Blue Line");
        AssertString(steps[1].Subtitle).IsEqual("1 stop");
        AssertThat(steps[1].AccentColor).IsEqual(Colors.CornflowerBlue);

        AssertThat(steps[2].Kind).IsEqual(ItineraryStepKind.Walk);
        AssertString(steps[2].Title).IsEqual("Walk to destination");
    }

    [TestCase]
    public void BuildSteps_MultiLineCommute_LabelsStopToStopWalkAsTransfer()
    {
        var origin = AutoFree(new Node2D { GlobalPosition = new Vector2(0, 0) });
        var stopA = AutoFree(new BusStop { GlobalPosition = new Vector2(10, 0) });
        var stopB = AutoFree(new BusStop { GlobalPosition = new Vector2(60, 0) });
        var stopC = AutoFree(new BusStop { GlobalPosition = new Vector2(110, 0) });
        var stopD = AutoFree(new BusStop { GlobalPosition = new Vector2(120, 0) });
        var stopE = AutoFree(new BusStop { GlobalPosition = new Vector2(220, 0) });
        var destination = AutoFree(new Node2D { GlobalPosition = new Vector2(230, 0) });

        var blueLine = AutoFree(new BusLine
        {
            ColorName = "Blue",
            Color = Colors.Blue,
            Path = [stopA, stopB, stopC]
        });

        var orangeLine = AutoFree(new BusLine
        {
            ColorName = "Orange",
            Color = Colors.Orange,
            Path = [stopD, stopE]
        });

        var commute = new Commute([
            new WalkSegment(origin, stopA),
            new RideSegment(blueLine, stopA, stopC),
            new WalkSegment(stopC, stopD),
            new RideSegment(orangeLine, stopD, stopE),
            new WalkSegment(stopE, destination)
        ]);

        List<ItineraryStep> steps = ItineraryDisplayModel.BuildSteps(commute);

        AssertInt(steps.Count).IsEqual(5);
        AssertString(steps[1].Subtitle).IsEqual("2 stops");
        AssertThat(steps[2].Kind).IsEqual(ItineraryStepKind.Transfer);
        AssertString(steps[2].Title).IsEqual("Transfer");
        AssertThat(steps[3].Kind).IsEqual(ItineraryStepKind.Ride);
        AssertString(steps[3].Title).IsEqual("Orange Line");
    }
}
