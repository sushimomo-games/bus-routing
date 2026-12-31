using Godot;
using System.Collections.Generic;
using System.Linq;
using static BusRouting.BusLineEditing.EditorState;
using static BusRouting.Levels.LevelState;
using static BusRouting.Utils.LineFactory;
using static BusRouting.Utils.Constants.Path;
using static BusRouting.BusLineEditing.BusLineCreationStep;
using BusRouting.BusLines;
using BusRouting.Levels;
using BusRouting.Road;
using BusRouting.Utils;
using BusRouting.Utils.Constants;
using BusRouting.BusStops;
using BusRouting.Save;
using BusRouting.UI.Errors;
using BusRouting.Utils.ExtensionClasses;




namespace BusRouting.BusLineEditing;

public partial class BusLineEditor : Node
{
    private static Line2D _mouseTrackingLine { get; set; }
    public static Line2D MouseTrackingLine => _mouseTrackingLine;

    /// <summary>
    /// The bus line that is currently being created or edited.
    /// </summary>
    private static BusLine _busLineInProgress;
    public static BusLine BusLineInProgress => _busLineInProgress;

    /// <summary>
    /// Tracks which disjointed segment the user is actively drawing from.
    /// </summary>
    private static DraftSegment _activeSegment;

    /// <summary>
    /// Tracks all the (disjointed) segments that make up the bus line currently
    /// being created or edited. Each segment is a temporary representation of
    /// a portion of the bus line, allowing for flexible editing and
    /// visualization before finalizing the route.
    /// </summary>
    public static List<DraftSegment> DraftLineSegments { get; set; } = [];
    private static bool _isEditingFromStart;
    public static bool IsEditingFromStart => _isEditingFromStart;
    private static Label _creatingNewLineLabel;

    public static bool IsInEditingMode { get; private set; }

    /// <summary>
    /// The finished line being edited. Its visual is hidden during the edit, so it
    /// doesn't show through where the draft has been sliced.
    /// </summary>
    private static BusLine _editedBusLine;

    /// <summary>
    /// Obtains the road node to begin the the mouse tracking from, and what
    /// color the line should be drawn in.
    /// </summary>
    /// <param name="node">Starting node for the mouse tracking line</param>
    /// <param name="color">Color for the mouse tracking line</param>
    private static void BeginMouseTrackingLineAt(RoadNode node, Color color)
    {
        _mouseTrackingLine = CreateLineAt(node.GlobalPosition);
        _mouseTrackingLine.DefaultColor = color;
        CurrentLevel.AddChild(_mouseTrackingLine);
    }

    /// <summary>
	/// Draws a line that follows the user's cursor, providing visual feedback
	/// during the bus line creation process. This method is called every
	/// frame while the user is actively creating a bus line, allowing them to
	/// see where the next segment will be drawn as they move the mouse.
	/// <param name="mousePosition">The current position of the mouse in the game world.</param>
	public static void DrawMouseTrackingLine(Vector2 mousePosition)
    {
        if (CurrentBusLineCreationStep != AddingSubsequentStops && CurrentBusLineCreationStep != ContinuingEdit)
            return;

        if (MouseTrackingLine == null || _activeSegment == null)
            return;

        var activeNode = _isEditingFromStart ? _activeSegment.FirstNode : _activeSegment.LastNode;

        RoadNode snappedNeighbor = FindClosestValidNeighbor(activeNode, mousePosition, GlobalConstants.LineEditorSnapRadiusPixels);
        if (snappedNeighbor != null)
        {
            if (Input.IsMouseButtonPressed(MouseButton.Left)
                && mousePosition.DistanceTo(snappedNeighbor.GlobalPosition) <= GlobalConstants.LineEditorAutoConnectRadiusPixels)
            {
                ContinueBusLineCreation(snappedNeighbor);
                return;
            }

            MouseTrackingLine.DefaultColor = _busLineInProgress.Color;
            SetMouseTrackingLineEndpoint(snappedNeighbor.GlobalPosition, smooth: true);
            return;
        }

        Color targetColor = _busLineInProgress.Color;

        if (HoveredNode != null && HoveredNode != activeNode)
        {
            if (DraftLineSegments.DoesEdgeExistBetween(activeNode, HoveredNode) || !activeNode.Neighbors.Contains(HoveredNode))
            {
                targetColor = new Color(1.0f, 0.0f, 0.0f, 0.5f);
            }
        }

        MouseTrackingLine.DefaultColor = targetColor;
        SetMouseTrackingLineEndpoint(mousePosition, smooth: false);
    }

    private static void SetMouseTrackingLineEndpoint(Vector2 endpointPosition, bool smooth)
    {
        if (MouseTrackingLine.GetPointCount() < 2)
        {
            MouseTrackingLine.AddPoint(endpointPosition);
            return;
        }

        int lastIndex = MouseTrackingLine.GetPointCount() - 1;
        Vector2 nextPosition = smooth
            ? MouseTrackingLine.GetPointPosition(lastIndex).Lerp(endpointPosition, 0.35f)
            : endpointPosition;
        MouseTrackingLine.SetPointPosition(lastIndex, nextPosition);
    }

    private static RoadNode FindClosestValidNeighbor(RoadNode activeNode, Vector2 mousePosition, float maxDistancePixels)
    {
        RoadNode closestNeighbor = null;
        float closestDistance = maxDistancePixels;

        foreach (RoadNode neighbor in activeNode.Neighbors)
        {
            if (!GodotObject.IsInstanceValid(neighbor))
                continue;

            if (DraftLineSegments.DoesEdgeExistBetween(activeNode, neighbor))
                continue;

            float distance = mousePosition.DistanceTo(neighbor.GlobalPosition);
            if (distance <= closestDistance)
            {
                closestDistance = distance;
                closestNeighbor = neighbor;
            }
        }

        return closestNeighbor;
    }

    /// <summary>
    /// Starts a new draft segment for the bus line creation process,
    /// beginning at the specified start node.This method is called when the
    /// user clicks on a road node.
    /// </summary>
    /// <param name="startNode">Node to begin the segment at</param>
    public static void StartNewSegment(RoadNode startNode)
    {
        if (startNode == null || _busLineInProgress == null) return;

        var newSegment = new DraftSegment(startNode, _busLineInProgress);
        _busLineInProgress.AddChild(newSegment); // Keeps it grouped visually under the bus line node

        DraftLineSegments.Add(newSegment);
        _activeSegment = newSegment;
        BusLineEditDimmer.Refresh();
    }

    /// <summary>
    /// Continues the bus line creation process by adding a new node to the
    /// currently active draft segment.
    /// </summary>
    /// <param name="nextNode">The next node to add to the active segment.</param>
    public static void ContinueBusLineCreation(RoadNode nextNode)
    {
        if (_activeSegment == null) return;

        var activeNode = _isEditingFromStart ? _activeSegment.FirstNode : _activeSegment.LastNode;
        if (activeNode == nextNode) return;

        // Prevents drawing over ANY existing segment, stopping K-turns entirely.
        if (DraftLineSegments.DoesEdgeExistBetween(activeNode, nextNode))
        {

            GD.Print("Invalid route: Cannot traverse the same road twice.");
            ErrorMessage errorMessage = CurrentLevel.GetNode<ErrorMessage>(ErrorMessageNode);
            errorMessage.DisplayMessage("Cannot route a bus over the same road twice.");
            return;
        }

        if (!activeNode.Neighbors.Contains(nextNode))
        {
            // Cache whether we are Creating or Editing
            var previousStep = CurrentBusLineCreationStep;

            // This safely terminates the line visual, but overrides state to PausedCreation
            FinalizeDraftSegment();

            // Restore the correct active mode
            CurrentBusLineCreationStep = previousStep;

            Record(() => StartNewSegment(nextNode));
            _isEditingFromStart = false;
            BeginMouseTrackingLineAt(nextNode, _busLineInProgress.Color);
            return;
        }

        Record(() =>
        {
            if (_isEditingFromStart)
                _activeSegment.Prepend(nextNode);
            else
                _activeSegment.Append(nextNode);
            CheckAndMergeSegments();
        });
        BusLineEditDimmer.Refresh();

        var newActiveNode = _isEditingFromStart ? _activeSegment.FirstNode : _activeSegment.LastNode;

        _mouseTrackingLine?.QueueFree();
        BeginMouseTrackingLineAt(newActiveNode, _busLineInProgress.Color);
    }

    /// <summary>
    /// Finalizes the bus line creation process, performing validation checks,
    /// either committing the new bus line or cleaning up if validation fails.
    /// This method is called when the user clicks the "End Bus Line" button.
    /// </summary>
    public static void FinalizeBusLineCreation()
    {
        ErrorMessage errorMessage = CurrentLevel.GetNode<ErrorMessage>(ErrorMessageNode);

        if (DraftLineSegments.Count > 1)
        {
            errorMessage.DisplayMessage("Connect all route segments before finalizing.");
            return;
        }

        if (DraftLineSegments.Count == 0 || DraftLineSegments[0].Nodes.Count < 2)
        {
            errorMessage.DisplayMessage("BusLine must have at least 2 stops");
            CleanupFailedBusLine();
            return;
        }

        _busLineInProgress.SetPath(DraftLineSegments[0].Nodes);

        DraftLineSegments[0].QueueFree();
        DraftLineSegments.Clear();

        RoadNode firstNode = _busLineInProgress.Path[0];
        RoadNode lastNode = _busLineInProgress.Path[^1];

        if (firstNode is not BusStop || lastNode is not BusStop)
        {
            errorMessage.DisplayMessage("BusLine must start and end at a bus stop");
            CleanupFailedBusLine();
        }
        else
        {
            LevelState.AllBusLines.Add(_busLineInProgress);
            History.LogEdit(new FinalizeBusLineEdit(_busLineInProgress));
            RefreshAllBusLineVisuals();
            UpdateAllHouseStatuses();

            ResetState();
            SaveGame.SaveCurrentLevel();
        }
    }

    /// <summary>
    /// Cancels the current bus line creation or edit session, discarding any
    /// draft segments and restoring the original line if editing.
    /// </summary>
    public static void CancelBusLineEditOrCreation()
    {
        if (CurrentBusLineCreationStep == NotCreating)
            return;

        if (IsInEditingMode)
        {
            foreach (var segment in DraftLineSegments)
                segment.QueueFree();
            DraftLineSegments.Clear();

            if (GodotObject.IsInstanceValid(_busLineInProgress))
                _busLineInProgress.QueueFree();

            ResetState();
            LevelState.RefreshAllBusLineVisuals();
            return;
        }

        if (GodotObject.IsInstanceValid(_busLineInProgress))
        {
            CleanupFailedBusLine();
            return;
        }

        ResetState();
    }

    /// <summary>
    /// Cleans up the current bus line in progress if the creation process
    /// fails due to validation errors (e.g., not enough stops, not
    /// starting/ending at bus stops). This method returns the bus line's color
    /// to the pool and frees the temporary bus line.
    /// </summary>
    private static void CleanupFailedBusLine()
    {
        var busLineInProgressColor = new KeyValuePair<string, Color>
        (
            _busLineInProgress.ColorName,
            _busLineInProgress.Color
        );
        foreach (var segment in DraftLineSegments)
            segment.QueueFree();
        DraftLineSegments.Clear();
        ReturnBusLineColor(busLineInProgressColor);
        _busLineInProgress.QueueFree();
        ResetState();
    }

    /// <summary>
    /// Finalizes the current draft segment, removing the mouse tracking line
    /// and pauses bus line creation until the user clicks on a node to resume.
    /// This method is called when the user completes a segment.
    /// </summary>
    public static void FinalizeDraftSegment()
    {
        if (_busLineInProgress == null) return;

        CurrentBusLineCreationStep = PausedCreation;
        _mouseTrackingLine?.QueueFree();
        _mouseTrackingLine = null;
    }

    public static bool CanResumeBusLineCreation(RoadNode clickedNode)
    {
        if (_busLineInProgress == null || CurrentBusLineCreationStep != PausedCreation)
            return false;

        // Loop through ALL draft segments to see if we clicked an endpoint
        foreach (var segment in DraftLineSegments)
        {
            if (clickedNode == segment.FirstNode)
            {
                _activeSegment = segment;
                _isEditingFromStart = true;
                CurrentBusLineCreationStep = AddingSubsequentStops;
                BeginMouseTrackingLineAt(clickedNode, _busLineInProgress.Color);
                return true;
            }
            else if (clickedNode == segment.LastNode)
            {
                _activeSegment = segment;
                _isEditingFromStart = false;
                CurrentBusLineCreationStep = AddingSubsequentStops;
                BeginMouseTrackingLineAt(clickedNode, _busLineInProgress.Color);
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Starts a completely new disjointed segment while the editor is in a paused state.
    /// </summary>
    public static void BeginNewDisjointedSegment(RoadNode startNode)
    {
        if (_busLineInProgress == null) return;

        if (DraftLineSegments.IsNodeInternal(startNode))
        {
            GD.Print("Cannot branch off the middle of an existing route.");
            return;
        }

        GD.Print($"[DEBUG - Editor] Jumping to start new segment at {startNode.Name}");

        CurrentBusLineCreationStep = AddingSubsequentStops;
        _isEditingFromStart = false;

        Record(() => StartNewSegment(startNode));
        _activeSegment = DraftLineSegments.Last();

        BeginMouseTrackingLineAt(startNode, _busLineInProgress.Color);
    }

    public static void StartBusLineEdit(BusLine busLine, RoadNode clickedNode)
    {
        DraftHistory.Clear();
        IsInEditingMode = true;
        CurrentBusLineCreationStep = ContinuingEdit;
        GD.Print($"Starting to edit busLine: {busLine.ColorName}");

        // The BusLine constructor takes the next color out of the pool. This temporary
        // draft is only a copy of a line that already has a color, so give that pool
        // color straight back. Otherwise every edit uses up a color and the next new
        // line gets the wrong one.
        _busLineInProgress = new BusLine();
        ReturnBusLineColor(new KeyValuePair<string, Color>(
            _busLineInProgress.ColorName, _busLineInProgress.Color));
        _busLineInProgress.ColorName = busLine.ColorName;
        _busLineInProgress.Color = busLine.Color;
        CurrentLevel.AddChild(_busLineInProgress);

        _editedBusLine = busLine;
        if (busLine.Visual != null) busLine.Visual.Visible = false;

        // Push the existing path into a draft segment so it can be edited
        StartNewSegment(busLine.Path[0]);
        for (int i = 1; i < busLine.Path.Count; i++)
        {
            DraftLineSegments[0].Append(busLine.Path[i]);
        }

        _activeSegment = DraftLineSegments[0];
        _isEditingFromStart = _activeSegment.FirstNode == clickedNode;

        BeginMouseTrackingLineAt(clickedNode, busLine.Color);
        CurrentLevel.GetNode<Control>(LineEditorBannerNode).Visible = true;
        CurrentLevel.GetNode<Label>(LineEditorStatusLabelNode).Text = $"Editing {busLine.ColorName} Line";
        BusLineEditDimmer.Refresh();
    }

    /// <summary>
    /// Saves the edited bus line and leaves the editor.
    /// </summary>
    /// <remarks>
    /// The line is only saved once it is one connected route that starts and ends at
    /// a bus stop. Otherwise an error is shown and the editor stays open, so the player
    /// can reconnect the sliced pieces with Add Line, or undo.
    /// </remarks>
    public static void FinalizeBusLineEdit()
    {
        ErrorMessage errorMessage = CurrentLevel.GetNode<ErrorMessage>(ErrorMessageNode);

        if (DraftLineSegments.Count > 1)
        {
            errorMessage.DisplayMessage("Connect all route segments before finalizing edit.");
            return;
        }

        // Slicing every road leaves no segments. Treat that as a line that is too short.
        if (DraftLineSegments.Count == 0 || DraftLineSegments[0].Nodes.Count < 2)
        {
            errorMessage.DisplayMessage("BusLine must have at least 2 stops");
            return;
        }

        var nodes = DraftLineSegments[0].Nodes;
        if (nodes.First() is not BusStop || nodes.Last() is not BusStop)
        {
            errorMessage.DisplayMessage("BusLine must start and end at a bus stop");
            return;
        }

        GD.Print($"BusLine edit successful. New path: {string.Join(", ", nodes.Select(node => node.Name))}.");
        SelectedBusLine.SetPath(nodes);
        UpdateAllHouseStatuses();

        // Clean up the draft segment and the temporary editing duplicate
        DraftLineSegments[0].QueueFree();
        DraftLineSegments.Clear();

        LevelState.RefreshAllBusLineVisuals();
        _busLineInProgress.QueueFree();
        _busLineInProgress = null;
        ResetState();
        SaveGame.SaveCurrentLevel();
    }

    /// <summary>
    /// Called by the Add Line button. While a bus line is being edited, it does not
    /// start a second bus line. It turns slice mode off and pauses the edit, so the
    /// player can click a segment end and draw to reconnect the pieces of the same line.
    /// </summary>
    /// <returns>True if an edit is in progress and drawing was resumed.</returns>
    public static bool ResumeDrawingInEdit()
    {
        // Edit was clicked but no end stop yet. Start the edit here, like Slice does.
        if (!IsInEditingMode && CurrentBusLineCreationStep == BeginningEdit
            && GodotObject.IsInstanceValid(SelectedBusLine) && SelectedBusLine.Path.Count > 0)
        {
            StartBusLineEdit(SelectedBusLine, SelectedBusLine.Path[^1]);
        }

        if (!IsInEditingMode) return false;

        FinalizeDraftSegment(); // removes the mouse tracking line and pauses the edit
        return true;
    }

    /// <summary>
    /// Resets the editor state to its default values, clearing any temporary
    /// data and hiding UI elements related to bus line creation or editing.
    /// This method is called after a bus line creation or edit process is
    /// completed or canceled.
    /// </summary>
    public static void ResetState()
    {
        if (GodotObject.IsInstanceValid(_editedBusLine) && _editedBusLine.Visual != null)
            _editedBusLine.Visual.Visible = true;
        _editedBusLine = null;

        IsInEditingMode = false;
        CurrentLevel.GetNode<Control>(LineEditorBannerNode).Visible = false;
        _busLineInProgress = null;
        _activeSegment = null;
        _mouseTrackingLine?.QueueFree();
        _mouseTrackingLine = null;
        EditorState.ActiveTool = EditorTool.None;
        _isEditingFromStart = false;
        DraftHistory.Clear();
        BusLineEditDimmer.Refresh();
    }

    /// <summary>
    /// Begins a new bus line creation process starting from the specified node.
    /// This method initializes the necessary state and visual elements for the user to start defining a new bus route.
    /// </summary>
    /// <param name="startNode">The node from which to start the bus line creation.</param>
    public static void StartBusLineCreation(RoadNode startNode)
    {
        DraftHistory.Clear();
        _creatingNewLineLabel = CurrentLevel.GetNode<Label>(LineEditorStatusLabelNode);
        CurrentBusLineCreationStep = AddingSubsequentStops;
        _isEditingFromStart = false;
        _busLineInProgress = new BusLine();
        CurrentLevel.AddChild(_busLineInProgress);

        _creatingNewLineLabel.Text = $"Creating {_busLineInProgress.ColorName} Line";
        CurrentLevel.GetNode<Control>(LineEditorBannerNode).Visible = true;

        StartNewSegment(startNode);
        _activeSegment = DraftLineSegments.Last();

        BeginMouseTrackingLineAt(startNode, _busLineInProgress.Color);
    }

    /// <summary>
    /// Checks all draft segments to see if any can be merged together.
    /// </summary>
    private static void CheckAndMergeSegments()
    {
        var segments = DraftLineSegments;

        for (int i = 0; i < segments.Count; i++)
        {
            for (int j = i + 1; j < segments.Count; j++)
            {
                if (segments[i].CanMergeWith(segments[j]))
                {
                    GD.Print($"[DEBUG - Editor] Collision detected between segment {i} and {j}!");

                    var segmentToAbsorb = segments[j];

                    // Check if EITHER the absorbed segment or the absorbing segment was active
                    bool wasActive = _activeSegment == segmentToAbsorb || _activeSegment == segments[i];

                    segments[i].MergeWith(segmentToAbsorb);

                    segmentToAbsorb.QueueFree();
                    segments.RemoveAt(j);

                    if (wasActive)
                    {
                        FinalizeDraftSegment();
                    }

                    return;
                }
            }
        }
    }

    /// <summary>
    /// Turns slice mode on or off while a bus line is being edited.
    /// If Edit was clicked but no end stop yet, this starts the edit first.
    /// </summary>
    /// <remarks>
    /// Turning it on stops drawing and removes the mouse tracking line. Turning it off
    /// pauses the edit, so the player clicks a segment endpoint to keep drawing.
    /// </remarks>
    public static void ToggleSlicing()
    {
        // After Edit is clicked, the edit only starts once an end stop is clicked. Start it here instead.
        if (!IsInEditingMode && CurrentBusLineCreationStep == BeginningEdit
            && GodotObject.IsInstanceValid(SelectedBusLine) && SelectedBusLine.Path.Count > 0)
        {
            StartBusLineEdit(SelectedBusLine, SelectedBusLine.Path[0]);
        }

        if (!IsInEditingMode)
        {
            CurrentLevel.GetNode<ErrorMessage>(ErrorMessageNode)
                .DisplayMessage("Edit a bus line before slicing it.");
            return;
        }

        if (CurrentBusLineCreationStep == Slicing)
        {
            CurrentBusLineCreationStep = PausedCreation;
            return;
        }

        FinalizeDraftSegment();
        CurrentBusLineCreationStep = Slicing;
    }

    /// <summary>
    /// Removes one road from a draft segment and logs a <see cref="SliceEdit"/>.
    /// </summary>
    /// <param name="segment">The segment the player clicked.</param>
    /// <param name="road">The road from segment.Nodes[road] to segment.Nodes[road + 1].</param>
    /// <remarks>
    /// The segment splits into the part before the road and the part after it.
    /// A part with only one node has no roads left, so it is dropped.
    /// </remarks>
    public static void SliceDraftSegment(DraftSegment segment, int road)
    {
        if (CurrentBusLineCreationStep != Slicing) return;

        int position = DraftLineSegments.IndexOf(segment);
        if (position < 0 || road < 0 || road >= segment.Nodes.Count - 1) return;

        Record(() =>
        {
            var nodes = segment.Nodes;
            var parts = new[]
            {
                nodes.GetRange(0, road + 1),
                nodes.GetRange(road + 1, nodes.Count - road - 1)
            };

            segment.QueueFree();
            DraftLineSegments.RemoveAt(position);
            DraftLineSegments.InsertRange(position,
                parts.Where(part => part.Count >= 2).Select(CreateSegment));

            if (_activeSegment == segment) _activeSegment = DraftLineSegments.LastOrDefault();
        }, (before, after) => new SliceEdit(before, after));
        BusLineEditDimmer.Refresh();
    }

    /// <summary>
    /// Creates a draft segment through the given nodes, as a child of the bus line in progress.
    /// It is not added to <see cref="DraftLineSegments"/>.
    /// </summary>
    private static DraftSegment CreateSegment(List<RoadNode> nodes)
    {
        var segment = new DraftSegment(nodes[0], _busLineInProgress);
        _busLineInProgress.AddChild(segment);
        for (int i = 1; i < nodes.Count; i++)
            segment.Append(nodes[i]);
        return segment;
    }

    /// <summary>
    /// Replaces the current draft segments with ones rebuilt from a snapshot,
	/// then repairs the editor's cursor state so drawing can continue.
	/// </summary>
	/// <param name="snapshot">
	/// The segments to restore, one list of road nodes per segment, as produced
	/// by <see cref="LineEdit.Snapshot"/>. Empty lists are skipped.
	/// </param>
	/// <remarks>
	/// Frees every existing draft segment and the mouse tracking line, then
	/// creates new <see cref="DraftSegment"/> instances as children of the bus
	/// line in progress. The last restored segment becomes the active segment,
	/// editing direction is reset to the end of the segment, and the creation
	/// step is set to <c>PausedCreation</c> unless slice mode is on. No mouse
	/// tracking line is started, so nothing follows the cursor until the user
	/// clicks a segment endpoint.
	/// </remarks>
	public static void RestoreSegments(List<List<RoadNode>> snapshot)
    {
        if (_busLineInProgress == null) return;

        foreach (var seg in DraftLineSegments)
            seg.QueueFree();
        DraftLineSegments.Clear();
        _mouseTrackingLine?.QueueFree();
        _mouseTrackingLine = null;

        foreach (var nodes in snapshot)
        {
            if (nodes.Count == 0) continue;
            DraftLineSegments.Add(CreateSegment(nodes));
        }

        _activeSegment = DraftLineSegments.LastOrDefault();
        _isEditingFromStart = false;

        // Undoing a slice keeps slice mode on.
        if (_activeSegment != null && CurrentBusLineCreationStep != Slicing)
            CurrentBusLineCreationStep = PausedCreation;

        BusLineEditDimmer.Refresh();
    }

    /// <summary>
    /// Runs a change to the draft segments and logs it to the undo history as
    /// a before and after snapshot.
    /// </summary>
    /// <param name="mutate">
    /// The action that modifies <see cref="DraftLineSegments"/>. It runs exactly
    /// once between the two snapshots.
    /// </param>
    /// <remarks>
    /// All user-driven changes to the draft segments should go through this
    /// method so that they can be undone. Setup code that creates the initial
    /// segment, such as <see cref="StartBusLineCreation"/> and
    /// <see cref="StartBusLineEdit"/>, deliberately does not, so the first
    /// segment of a session is not undoable.
    /// </remarks>
    /// <param name="makeEdit">
    /// Builds the edit from the before and after snapshots. Defaults to a <see cref="LineEdit"/>.
    /// </param>
    private static void Record(
        System.Action mutate,
        System.Func<List<List<RoadNode>>, List<List<RoadNode>>, LineEdit> makeEdit = null)
    {
        var before = LineEdit.Snapshot(DraftLineSegments);
        GD.Print("[DEBUG - Editor] Recording edit: " + before.Count + " segments before, " + DraftLineSegments.Sum(s => s.Nodes.Count) + " nodes total.");
        mutate();
        var after = LineEdit.Snapshot(DraftLineSegments);
        GD.Print("[DEBUG - Editor] Recording edit: " + after.Count + " segments after, " + DraftLineSegments.Sum(s => s.Nodes.Count) + " nodes total.");
        DraftHistory.LogEdit(makeEdit?.Invoke(before, after) ?? new LineEdit(before, after));
    }

}
