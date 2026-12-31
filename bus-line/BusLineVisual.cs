using Godot;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static BusRouting.Utils.PathGeometry;

using Vector2 = Godot.Vector2;
using BusRouting.Road;
using BusRouting.Utils;
using BusRouting.Buildings.Houses;
using BusRouting.BusLineEditing;
using BusRouting.BusStops;
using BusRouting.Levels;
using BusRouting.Utils.Constants;
using BusRouting.Utils.ExtensionClasses;




namespace BusRouting.BusLines;

public partial class BusLineVisual : Node2D
{
    private BusLine _busLine;
    private Line2D _line;
    private BusLineFleetVisual _fleetVisual;

    private readonly List<Line2D> _highlightLines = new();
    private readonly List<Tween> _highlightTweens = new();
    private Tween _hoverTween;
    private Tween _offsetTween;
    private const float OffsetTransitionSeconds = 0.18f;

    /// <summary>
    /// The base width of the bus line when not hovered over.
    /// </summary>
    public float LineWidth { get; set; } = 8.0f;

    /// <summary>
    /// The width of the bus line when hovered over by the mouse cursor.
    /// </summary>
    public float HoveredLineWidth { get; set; } = 11.5f;

    /// <summary>
    /// The spacing between parallel bus lines when they share the same road
    /// segment.
    /// </summary>
    public float LineSpacing { get; set; } = 8.0f;

    /// <summary>
    /// The duration of the transition when a bus line is hovered over or
    /// un-hovered. Higher values create a slower, smoother transition,
    /// while lower values make the transition snappier.
    /// </summary>
    private const float HoverTransitionSeconds = 0.1f;

    /// <summary>
    /// The alpha value of bus lines that are not hovered over when another
    /// line is hovered. Higher values make the lines more visible, while
    /// lower values make them more transparent.
    /// </summary>
    private const float DimmedLineAlpha = 0.6f;

    public BusLineVisual(BusLine busLine)
    {
        _busLine = busLine;
        _line = new Line2D
        {
            Width = LineWidth,
            DefaultColor = busLine.Color,
            BeginCapMode = Line2D.LineCapMode.Round,
            EndCapMode = Line2D.LineCapMode.Round,
            JointMode = Line2D.LineJointMode.Round
        };
        AddChild(_line);

        _fleetVisual = new BusLineFleetVisual(busLine, _line);
        AddChild(_fleetVisual);

        // _highlightLine = new Line2D
        // {
        //     Width = LineWidth + 4.0f,
        //     DefaultColor = busLine.Color.Lightened(0.4f),
        //     ZIndex = 0,
        //     Modulate = new Color(1, 1, 1, 0),
        //     BeginCapMode = Line2D.LineCapMode.Round,
        //     EndCapMode = Line2D.LineCapMode.Round,
        //     JointMode = Line2D.LineJointMode.Round
        // };
        // AddChild(_highlightLine);
    }

    public override void _Ready()
    {
        UpdateVisual();
    }

    /// <summary>
    /// Rebuilds the visual from the default bus line path.
    /// </summary>
    public void UpdateVisual()
    {
        UpdateVisualFromPath(_busLine.Path);
    }

    /// <summary>
    /// NEW: Rebuilds the visual from an explicit, custom path (Perfect for DraftSegments!)
    /// </summary>
    public void UpdateVisualFromPath(List<RoadNode> path)
    {
        if (_offsetTween != null && IsInstanceValid(_offsetTween))
            _offsetTween.Kill();

        Vector2[] previousPoints = _line.Points;
        _line.ClearPoints();

        if (path == null || path.Count == 0)
        {
            _fleetVisual?.RebuildPath();
            return;
        }
        if (path.Count == 1)
        {
            _line.AddPoint(path[0].GlobalPosition);
            _fleetVisual?.RebuildPath();
            return;
        }

        for (int i = 0; i < path.Count; i++)
        {
            Vector2 currentPos = path[i].GlobalPosition;

            if (i == 0)
            {
                Vector2 dir = (path[1].GlobalPosition - currentPos).Normalized();
                Vector2 perp = new Vector2(-dir.Y, dir.X);
                float offset = LevelState.CalculateSegmentOffsetAmount(_busLine, path[0], path[1], LineSpacing);
                _line.AddPoint(currentPos + perp * offset);
            }
            else if (i == path.Count - 1)
            {
                Vector2 dir = (currentPos - path[i - 1].GlobalPosition).Normalized();
                Vector2 perp = new Vector2(-dir.Y, dir.X);
                float offset = LevelState.CalculateSegmentOffsetAmount(_busLine, path[i - 1], path[i], LineSpacing);
                _line.AddPoint(currentPos + perp * offset);
            }
            else
            {
                AddPointsAtIntersection(i, path);
            }
        }

        Vector2[] targetPoints = _line.Points;
        bool canAnimateSlide = IsInsideTree()
            && previousPoints.Length == targetPoints.Length
            && previousPoints.Length >= 2
            && HasPointShift(previousPoints, targetPoints);

        if (canAnimateSlide)
        {
            for (int index = 0; index < previousPoints.Length; index++)
            {
                _line.SetPointPosition(index, previousPoints[index]);
            }

            _offsetTween = CreateTween();
            _offsetTween.TweenMethod(
                Callable.From<float>(progress =>
                {
                    if (!IsInstanceValid(_line) || _line.GetPointCount() != targetPoints.Length)
                        return;

                    for (int index = 0; index < targetPoints.Length; index++)
                    {
                        _line.SetPointPosition(index, previousPoints[index].Lerp(targetPoints[index], progress));
                    }
                    _fleetVisual?.RebuildPath();
                }),
                0f,
                1f,
                OffsetTransitionSeconds)
                .SetTrans(Tween.TransitionType.Cubic)
                .SetEase(Tween.EaseType.Out);
            return;
        }

        _fleetVisual?.RebuildPath();
    }

    private static bool HasPointShift(Vector2[] previousPoints, Vector2[] targetPoints)
    {
        for (int index = 0; index < previousPoints.Length; index++)
        {
            if (!previousPoints[index].IsEqualApprox(targetPoints[index]))
                return true;
        }
        return false;
    }

    private void AddPointsAtIntersection(int nodeIndex, List<RoadNode> path)
    {
        Vector2 currentPos = path[nodeIndex].GlobalPosition;
        Vector2 prevPos = path[nodeIndex - 1].GlobalPosition;
        Vector2 nextPos = path[nodeIndex + 1].GlobalPosition;

        Vector2 dirBefore = (currentPos - prevPos).Normalized();
        Vector2 dirAfter = (nextPos - currentPos).Normalized();

        Vector2 perpBefore = new Vector2(-dirBefore.Y, dirBefore.X);
        Vector2 perpAfter = new Vector2(-dirAfter.Y, dirAfter.X);

        float offsetBefore = LevelState.CalculateSegmentOffsetAmount(_busLine, path[nodeIndex - 1], path[nodeIndex], LineSpacing);
        float offsetAfter = LevelState.CalculateSegmentOffsetAmount(_busLine, path[nodeIndex], path[nodeIndex + 1], LineSpacing);

        bool isCollinear = Mathf.Abs(dirBefore.Cross(dirAfter)) < 0.001f;
        bool sameOffset = Mathf.Abs(offsetBefore - offsetAfter) < 0.001f;

        if (isCollinear)
        {
            if (sameOffset)
            {
                _line.AddPoint(currentPos + perpBefore * offsetBefore);
            }
            else
            {
                _line.AddPoint(currentPos + perpBefore * offsetBefore);
                _line.AddPoint(currentPos + perpAfter * offsetAfter);
            }
        }
        else
        {
            Vector2 intersection = CalculateIntersection(prevPos, dirBefore, offsetBefore, currentPos, dirAfter, offsetAfter, currentPos);
            _line.AddPoint(intersection);
        }
    }

    public void AppendPoint(Vector2 position) => UpdateVisual();
    public void PrependPoint(Vector2 position) => UpdateVisual();
    public void ClearPoints() => _line.ClearPoints();
    public Line2D GetLine2D() => _line;

    /// <summary>
    /// Smoothly updates this line's width, z-order, and opacity for hover feedback.
    /// </summary>
    public void SetHoverState(bool isHovered, bool isDimmed)
    {
        if (!IsInsideTree() || !IsInstanceValid(_line))
            return;

        ZIndex = isHovered ? 1 : 0;

        float targetWidth = isHovered ? HoveredLineWidth : LineWidth;
        float targetAlpha = isDimmed ? DimmedLineAlpha : 1.0f;
        Color targetModulate = new(Modulate.R, Modulate.G, Modulate.B, targetAlpha);

        if (_hoverTween != null && IsInstanceValid(_hoverTween))
            _hoverTween.Kill();

        _hoverTween = CreateTween().SetParallel(true);
        _hoverTween.TweenProperty(_line, "width", targetWidth, HoverTransitionSeconds)
            .SetTrans(Tween.TransitionType.Sine)
            .SetEase(Tween.EaseType.Out);
        _hoverTween.TweenProperty(this, "modulate", targetModulate, HoverTransitionSeconds)
            .SetTrans(Tween.TransitionType.Sine)
            .SetEase(Tween.EaseType.Out);
    }

    /// <summary>
    /// Highlights a specific segment of the bus line with a glow overlay.
    /// </summary>
    public void HighlightSegment(RoadNode nodeA, RoadNode nodeB)
    {
        HighlightPath(new List<RoadNode> { nodeA, nodeB });
    }

    /// <summary>
    /// Highlights a sequence of nodes on the bus line.
    /// </summary>
    public void HighlightPath(List<RoadNode> pathNodes)
    {
        if (pathNodes == null || pathNodes.Count < 2) return;

        Line2D highlightLine = new Line2D
        {
            Width = LineWidth + 4.0f,
            DefaultColor = _busLine.Color.Lightened(0.4f),
            ZIndex = 0,
            Modulate = new Color(1, 1, 1, 0),
            BeginCapMode = Line2D.LineCapMode.Round,
            EndCapMode = Line2D.LineCapMode.Round,
            JointMode = Line2D.LineJointMode.Round
        };

        AddChild(highlightLine);
        _highlightLines.Add(highlightLine);

        for (int i = 0; i < pathNodes.Count; i++)
        {
            Vector2 currentPos = pathNodes[i].GlobalPosition;

            if (i == 0)
            {
                Vector2 dir = (pathNodes[1].GlobalPosition - currentPos).Normalized();
                Vector2 perp = new Vector2(-dir.Y, dir.X);
                float offset = LevelState.CalculateSegmentOffsetAmount(_busLine, pathNodes[0], pathNodes[1], LineSpacing);
                highlightLine.AddPoint(currentPos + perp * offset);
            }
            else if (i == pathNodes.Count - 1)
            {
                Vector2 dir = (currentPos - pathNodes[i - 1].GlobalPosition).Normalized();
                Vector2 perp = new Vector2(-dir.Y, dir.X);
                float offset = LevelState.CalculateSegmentOffsetAmount(_busLine, pathNodes[i - 1], pathNodes[i], LineSpacing);
                highlightLine.AddPoint(currentPos + perp * offset);
            }
            else
            {
                AddPointsAtIntersectionForHighlight(i, pathNodes, highlightLine);
            }
        }

        Tween tween = CreateTween();

        tween.TweenProperty(
            highlightLine,
            "modulate",
            new Color(1, 1, 1, 1),
            0.2f
        )
        .SetTrans(Tween.TransitionType.Sine)
        .SetEase(Tween.EaseType.Out);

        _highlightTweens.Add(tween);

        // _highlightTween?.Kill();
        // _highlightTween = CreateTween();
        // _highlightTween.TweenProperty(_highlightLine, "modulate", new Color(1, 1, 1, 1), 0.2f)
        //                .SetTrans(Tween.TransitionType.Sine)
        //                .SetEase(Tween.EaseType.Out);
    }

    private void AddPointsAtIntersectionForHighlight(int nodeIndex, List<RoadNode> path, Line2D highlightLine)
    {
        Vector2 currentPos = path[nodeIndex].GlobalPosition;

        Vector2 prevPos = path[nodeIndex - 1].GlobalPosition;
        Vector2 nextPos = path[nodeIndex + 1].GlobalPosition;

        Vector2 dirBefore = (currentPos - prevPos).Normalized();
        Vector2 dirAfter = (nextPos - currentPos).Normalized();

        Vector2 perpBefore = new Vector2(-dirBefore.Y, dirBefore.X);
        Vector2 perpAfter = new Vector2(-dirAfter.Y, dirAfter.X);

        float offsetBefore = LevelState.CalculateSegmentOffsetAmount(_busLine, path[nodeIndex - 1], path[nodeIndex], LineSpacing);
        float offsetAfter = LevelState.CalculateSegmentOffsetAmount(_busLine, path[nodeIndex], path[nodeIndex + 1], LineSpacing);

        bool isCollinear = Mathf.Abs(dirBefore.Cross(dirAfter)) < 0.001f;
        bool sameOffset = Mathf.Abs(offsetBefore - offsetAfter) < 0.001f;

        if (isCollinear)
        {
            if (sameOffset)
            {
                highlightLine.AddPoint(currentPos + perpBefore * offsetBefore);
            }
            else
            {
                highlightLine.AddPoint(currentPos + perpBefore * offsetBefore);
                highlightLine.AddPoint(currentPos + perpAfter * offsetAfter);
            }
        }
        else
        {
            Vector2 intersection = CalculateIntersection(prevPos, dirBefore, offsetBefore, currentPos, dirAfter, offsetAfter, currentPos);
            highlightLine.AddPoint(intersection);
        }
    }

    /// <summary>
    /// Fades out the currently glowing highlight overlay segment.
    /// </summary>
    public void ClearHighlight()
    {
        for (int i = 0; i < _highlightLines.Count; i++)
        {
            Line2D highlightLine = _highlightLines[i];

            if (!IsInstanceValid(highlightLine)) continue;

            Tween tween = CreateTween();

            tween.TweenProperty(
                highlightLine,
                "modulate",
                new Color(1, 1, 1, 0),
                0.2f
            )
            .SetTrans(Tween.TransitionType.Sine)
            .SetEase(Tween.EaseType.Out);

            tween.TweenCallback(
                Callable.From(() =>
                {
                    if (IsInstanceValid(highlightLine)) highlightLine.QueueFree();
                })
            );
        }

        _highlightLines.Clear();
        _highlightTweens.Clear();
    }

    /// <summary>
    /// Maximum distance in pixels from a bus line segment that counts as clicking on it.
    /// </summary>
    public const float ClickTolerance = 10.0f;

    /// <summary>
    /// Returns true if the mouse is directly over a bus stop's clickable area
    /// or a house, so those take priority over selecting a bus line underneath.
    /// </summary>
    private bool IsMouseOverHigherPriorityTarget(Vector2 mousePos)
    {
        PhysicsPointQueryParameters2D query = new()
        {
            Position = mousePos,
            CollideWithAreas = true,
            CollideWithBodies = false,
            CollisionMask = CollisionLayer.BusStop | CollisionLayer.House
        };

        var results = GetWorld2D().DirectSpaceState.IntersectPoint(query);

        foreach (var result in results)
        {
            var collider = result["collider"].AsGodotObject();

            if (collider is Area2D area && (area.GetParent() is BusStop || area.GetParent() is House))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Returns the shortest distance in pixels from a world point to any
    /// rendered segment of this bus line, or <see cref="float.MaxValue"/> if
    /// the line has fewer than 2 points.
    /// </summary>
    public float GetDistanceToPoint(Vector2 worldPoint)
    {
        float minDistance = float.MaxValue;
        var points = _line.Points;

        for (int i = 0; i < points.Length - 1; i++)
        {
            Vector2 closest = Geometry2D.GetClosestPointToSegment(worldPoint, points[i], points[i + 1]);
            float distance = worldPoint.DistanceTo(closest);
            if (distance < minDistance)
            {
                minDistance = distance;
            }
        }

        return minDistance;
    }

    /// <summary>
    /// Selects this bus line in the information panel when left-clicked.
    /// </summary>
    public override void _UnhandledInput(InputEvent @event)
    {
        if (!Visible || GetParent() is not BusLine) return;
        if (EditorState.CurrentBusLineCreationStep != BusLineCreationStep.NotCreating) return;
        if (!@event.IsLeftMouseClick()) return;

        Vector2 mousePos = GetGlobalMousePosition();
        if (IsMouseOverHigherPriorityTarget(mousePos)) return;

        float distance = GetDistanceToPoint(mousePos);
        if (distance >= ClickTolerance) return;

        // When multiple lines run parallel on the same road, only the closest one handles the click.
        foreach (var otherLine in LevelState.AllBusLines)
        {
            if (otherLine == _busLine || otherLine.Visual == null || !otherLine.Visual.Visible) continue;
            if (otherLine.Visual.GetDistanceToPoint(mousePos) < distance)
            {
                return;
            }
        }

        LevelState.InformationPanel?.ShowBusLine(_busLine);
        GetViewport().SetInputAsHandled();
    }
}
