using Godot;
using System;
using static BusRouting.Levels.LevelState;
using static BusRouting.BusLineEditing.BusLineEditor;
using static BusRouting.BusLineEditing.BusLineCreationStep;
using static BusRouting.BusLineEditing.EditorState;
using BusRouting.BusLineEditing;
using BusRouting.BusLines;
using BusRouting.Road.Edge;
using BusRouting.Road.Intersection;
using BusRouting.Save;
using BusRouting.UI.LevelHud;
using BusRouting.UI.Menus.EndOfDay;
using BusRouting.Utils.Constants;



namespace BusRouting.Levels;

/// <summary>
/// This script is to be attached to the root of each level.
/// Handles level initialization and general level management tasks.
/// See also <seealso cref="LevelState"/> for level state management.
/// </summary>
public partial class Level : Node2D
{
    private const double AutoSaveIntervalSeconds = 30.0;

    /// <summary>
    /// Number of destination quotas the player must fill to complete this level's quota goal.
    /// </summary>
    [Export]
    public int TargetQuotasToFill { get; set; } = GlobalConstants.DefaultTargetQuotasToFill;

    /// <summary>
    /// City satisfaction fraction (0 to 1) the player must reach to complete this level's satisfaction goal.
    /// </summary>
    [Export(PropertyHint.Range, "0,1,0.01")]
    public float TargetCitySatisfaction { get; set; } = GlobalConstants.DefaultTargetSatisfaction;

    public override void _Ready()
    {
        _ = new LevelState();
        LevelState.CurrentLevel = this;

        DrawRoadEdges();

        Budget = Cost.InitialBudget;
        SaveGame.LoadCurrentLevel(this);

        DayState.BeginDay(this);
        DayClock dayClock = GetNode<DayClock>(Path.DayClockNode);
        dayClock.UpdateDayLabel();
        dayClock.DayEndRequested += FinishDay;

        var autoSaveTimer = new Timer
        {
            WaitTime = AutoSaveIntervalSeconds,
            OneShot = false,
            Autostart = true
        };
        autoSaveTimer.Timeout += OnAutoSaveTimeout;
        AddChild(autoSaveTimer);

        EditorState.OnCreationStepChanged += BusLineEditDimmer.Refresh;
        AddChild(new BusLineHoverController());
    }

    private void OnAutoSaveTimeout()
    {
        SaveGame.SaveCurrentLevel();
    }

    public override void _Process(double delta)
    {
        if (DayState.AdvanceTime(delta))
            FinishDay();

        if (CurrentBusLineCreationStep == AddingSubsequentStops
         || CurrentBusLineCreationStep == ContinuingEdit)
        {
            DrawMouseTrackingLine(GetGlobalMousePosition());
        }
    }

    private void FinishDay()
    {
        if (!DayState.IsDayActive)
            return;

        BusLineEditor.CancelBusLineEditOrCreation();
        EndOfDayScreen.CaptureLevelSnapshot(this);

        DayState.CompleteDay();
        if (!SaveGame.SaveCurrentLevel())
            GD.PushError("Could not save the level at the end of the day.");

        var endOfDayPack = GD.Load<PackedScene>(Path.EndOfDayScene);
        if (endOfDayPack == null)
        {
            GD.PushError($"Could not load the end-of-day scene at {Path.EndOfDayScene}");
            return;
        }

        var overlayLayer = new CanvasLayer
        {
            Layer = 10,
            ProcessMode = ProcessModeEnum.Always
        };

        var endOfDayScreen = endOfDayPack.Instantiate<EndOfDayScreen>();
        endOfDayScreen.ContinueRequested += () =>
        {
            GetTree().Paused = false;
            overlayLayer.QueueFree();
            DayState.BeginDay(this);
            GetNode<DayClock>(Path.DayClockNode).UpdateDayLabel();
        };

        overlayLayer.AddChild(endOfDayScreen);
        AddChild(overlayLayer);
        GetTree().Paused = true;
    }

    public override void _ExitTree()
    {
        EditorState.OnCreationStepChanged -= BusLineEditDimmer.Refresh;
        BusLineEditDimmer.Reset();

        LevelState.AllBusLines.Clear();
        LevelState.AllHouses.Clear();
        LevelState.AllDestinations.Clear();
        LevelState.AllBusStops.Clear();
        LevelState.AllRoadNodes.Clear();
        LevelState.AllRoadEdges.Clear();
        LevelState.ResetAvailableColors();
        LevelState.ResetCitySatisfaction();
        LevelState.CurrentLevel = null;
        LevelState.LevelUI = null;
        LevelState.InformationPanel = null;
    }

    public async void RefreshDerivedStateAfterLoad()
    {
        await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        if (!IsInsideTree())
            return;

        LevelState.UpdateAllHouseStatuses();
        LevelState.RefreshAllBusLineVisuals();
    }


    private void DrawRoadEdges()
    {
        var intersectionNodes = GetNode("IntersectionNodes").GetChildren();
        if (intersectionNodes == null)
        {
            GD.PrintErr("No RoadNodes found. Check if RoadNodes Node exists.");
            return;
        }

        var roadEdgeScene = GD.Load<PackedScene>(Path.RoadEdgeScene);

        foreach (Node node in intersectionNodes)
        {
            if (node is IntersectionNode intersectionNode)
            {
                foreach (IntersectionNode neighbor in intersectionNode.Neighbors)
                {
                    if (intersectionNode.GetInstanceId() < neighbor.GetInstanceId()) // Only draw edge once per pair (avoid duplicates)
                    {
                        var edge = roadEdgeScene.Instantiate<RoadEdge>();
                        AddChild(edge);
                        edge.SetEndpoints(intersectionNode, neighbor);
                    }
                }
            }
        }
    }

}
