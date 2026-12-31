using Godot;
using System.Collections.Generic;
using System.Linq;
using static BusRouting.Utils.Constants.GlobalConstants;
using BusRouting.Utils.Constants;
using BusRouting.Buildings.Houses;
using BusRouting.BusStops;
using BusRouting.Levels;



namespace BusRouting.BusLines;

/// <summary>
/// Animates crisp rectangular buses ping-ponging along a finalized bus line,
/// pausing briefly at each bus stop. The number of evenly-spaced buses scales
/// with the average BusUsageProbability of the houses served by the line.
/// </summary>
public partial class BusLineFleetVisual : Node2D
{
    private const float BusLengthPixels = 20.0f;
    private const float BusWidthPixels = 14.0f;
    private const float StopHitTolerancePixels = 14.0f;

    private readonly BusLine _busLine;
    private readonly Line2D _line2D;

    private Vector2[] _points = [];
    private float[] _cumulativeDistances = [];
    private float _totalLength;
    private List<float> _stopDistances = [];
    private readonly List<BusAgent> _buses = [];

    private sealed class BusAgent
    {
        public float Distance;
        public int Direction = 1;
        public float DwellRemaining;
    }

    public BusLineFleetVisual(BusLine busLine, Line2D line2D)
    {
        _busLine = busLine;
        _line2D = line2D;
    }

    public override void _Ready()
    {
        ZIndex = 1;
        LevelState.OnHouseStatusesUpdated += RefreshFleetSize;
        RebuildPath();
    }

    public override void _ExitTree()
    {
        LevelState.OnHouseStatusesUpdated -= RefreshFleetSize;
    }

    /// <summary>
    /// Maps an average bus usage probability (0 to 1) to the number of
    /// animated buses to display on the line. Returns 0 when no residents
    /// are using the line.
    /// </summary>
    public static int CalculateBusCount(float averageBusUsageProbability)
    {
        if (averageBusUsageProbability <= 0f)
            return 0;

        float clamped = Mathf.Clamp(averageBusUsageProbability, 0f, 1f);
        return Mathf.RoundToInt(Mathf.Lerp(MinVisualBusesPerLine, MaxVisualBusesPerLine, clamped));
    }

    /// <summary>
    /// Rebuilds the cached polyline distances and bus stop positions from the
    /// parent BusLineVisual's rendered Line2D.
    /// </summary>
    public void RebuildPath()
    {
        if (_busLine == null || !IsInstanceValid(_busLine) || _line2D == null || !IsInstanceValid(_line2D))
        {
            ClearFleet();
            return;
        }

        // Only animate finalized bus lines (not temporary draft lines).
        if (!LevelState.AllBusLines.Contains(_busLine))
        {
            ClearFleet();
            return;
        }

        _points = _line2D.Points;
        if (_points.Length < 2)
        {
            ClearFleet();
            return;
        }

        _cumulativeDistances = new float[_points.Length];
        _cumulativeDistances[0] = 0f;
        for (int index = 1; index < _points.Length; index++)
        {
            _cumulativeDistances[index] = _cumulativeDistances[index - 1]
                + _points[index - 1].DistanceTo(_points[index]);
        }

        _totalLength = _cumulativeDistances[^1];
        if (_totalLength <= 0.01f)
        {
            ClearFleet();
            return;
        }

        BuildStopDistances();
        RefreshFleetSize();
    }

    /// <summary>
    /// Updates the number of evenly-spaced buses based on the average
    /// BusUsageProbability of houses served by this bus line.
    /// </summary>
    public void RefreshFleetSize()
    {
        if (_totalLength <= 0.01f || _busLine == null || !IsInstanceValid(_busLine))
            return;

        if (!LevelState.AllBusLines.Contains(_busLine))
        {
            ClearFleet();
            return;
        }

        HashSet<House> servedHouses = _busLine.GetServedHouses();
        float averageProbability = servedHouses.Count > 0
            ? servedHouses.Average(house => house.BusUsageProbability)
            : 0f;

        int targetCount = CalculateBusCount(averageProbability);
        if (_buses.Count == targetCount)
            return;

        _buses.Clear();
        float roundTripLength = _totalLength * 2f;

        for (int index = 0; index < targetCount; index++)
        {
            float cyclePosition = (roundTripLength * index) / targetCount;
            if (cyclePosition <= _totalLength)
            {
                _buses.Add(new BusAgent { Distance = cyclePosition, Direction = 1 });
            }
            else
            {
                _buses.Add(new BusAgent { Distance = roundTripLength - cyclePosition, Direction = -1 });
            }
        }

        QueueRedraw();
    }

    public override void _Process(double delta)
    {
        if (_buses.Count == 0 || _totalLength <= 0.01f || !IsVisibleInTree())
            return;

        float deltaSeconds = (float)delta;
        float stepDistance = VisualBusSpeedPixelsPerSecond * deltaSeconds;

        foreach (BusAgent bus in _buses)
        {
            if (bus.DwellRemaining > 0f)
            {
                bus.DwellRemaining = Mathf.Max(0f, bus.DwellRemaining - deltaSeconds);
                continue;
            }

            float previousDistance = bus.Distance;
            float nextDistance = previousDistance + bus.Direction * stepDistance;

            if (nextDistance >= _totalLength)
            {
                bus.Distance = _totalLength;
                bus.Direction = -1;
                bus.DwellRemaining = VisualBusStopDwellSeconds;
                continue;
            }

            if (nextDistance <= 0f)
            {
                bus.Distance = 0f;
                bus.Direction = 1;
                bus.DwellRemaining = VisualBusStopDwellSeconds;
                continue;
            }

            if (TryFindPassedStopDistance(previousDistance, nextDistance, out float stopDistance))
            {
                bus.Distance = stopDistance;
                bus.DwellRemaining = VisualBusStopDwellSeconds;
                continue;
            }

            bus.Distance = nextDistance;
        }

        QueueRedraw();
    }

    public override void _Draw()
    {
        if (_buses.Count == 0 || _points.Length < 2)
            return;

        Rect2 busRect = new(
            -BusLengthPixels / 2f,
            -BusWidthPixels / 2f,
            BusLengthPixels,
            BusWidthPixels);

        foreach (BusAgent bus in _buses)
        {
            (Vector2 position, float angle) = SamplePositionAndAngle(bus.Distance, bus.Direction);
            DrawSetTransform(position, angle, Vector2.One);
            DrawRect(busRect, _busLine.Color, filled: true);
        }

        DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
    }

    private void ClearFleet()
    {
        _points = [];
        _cumulativeDistances = [];
        _totalLength = 0f;
        _stopDistances.Clear();
        _buses.Clear();
        QueueRedraw();
    }

    private void BuildStopDistances()
    {
        _stopDistances = [];
        var busStops = _busLine.Path.OfType<BusStop>().Where(GodotObject.IsInstanceValid).ToList();

        foreach (BusStop stop in busStops)
        {
            float bestDistance = -1f;
            float closestPixelDist = StopHitTolerancePixels;

            for (int index = 0; index < _points.Length; index++)
            {
                float pixelDist = _points[index].DistanceTo(stop.GlobalPosition);
                if (pixelDist < closestPixelDist)
                {
                    closestPixelDist = pixelDist;
                    bestDistance = _cumulativeDistances[index];
                }
            }

            if (bestDistance > 1f && bestDistance < _totalLength - 1f)
            {
                _stopDistances.Add(bestDistance);
            }
        }

        _stopDistances.Sort();
    }

    private bool TryFindPassedStopDistance(float previousDistance, float nextDistance, out float stopDistance)
    {
        if (nextDistance > previousDistance)
        {
            foreach (float candidate in _stopDistances)
            {
                if (candidate > previousDistance && candidate <= nextDistance)
                {
                    stopDistance = candidate;
                    return true;
                }
            }
        }
        else
        {
            for (int index = _stopDistances.Count - 1; index >= 0; index--)
            {
                float candidate = _stopDistances[index];
                if (candidate < previousDistance && candidate >= nextDistance)
                {
                    stopDistance = candidate;
                    return true;
                }
            }
        }

        stopDistance = 0f;
        return false;
    }

    private Vector2 SamplePosition(float distance)
    {
        float clamped = Mathf.Clamp(distance, 0f, _totalLength);

        for (int index = 0; index < _points.Length - 1; index++)
        {
            float segmentStart = _cumulativeDistances[index];
            float segmentEnd = _cumulativeDistances[index + 1];

            if (clamped <= segmentEnd || index == _points.Length - 2)
            {
                float segmentLength = segmentEnd - segmentStart;
                float t = segmentLength > 0f ? (clamped - segmentStart) / segmentLength : 0f;
                return _points[index].Lerp(_points[index + 1], t);
            }
        }

        return _points[0];
    }

    private (Vector2 Position, float Angle) SamplePositionAndAngle(float distance, int direction)
    {
        float halfWheelbase = BusLengthPixels * 0.5f;
        Vector2 frontAxle = SamplePosition(distance + direction * halfWheelbase);
        Vector2 rearAxle = SamplePosition(distance - direction * halfWheelbase);

        Vector2 centerPosition = (frontAxle + rearAxle) * 0.5f;
        Vector2 heading = frontAxle - rearAxle;
        float angle = heading.LengthSquared() > 0.0001f ? heading.Angle() : 0f;

        return (centerPosition, angle);
    }
}
