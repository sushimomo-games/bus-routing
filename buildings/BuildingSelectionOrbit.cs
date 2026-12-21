using Godot;

/// <summary>
/// Draws four sharp 90-degree corner brackets that gently breathe around a
/// selected building (sized from its LightOccluder2D bounds).
/// </summary>
public partial class BuildingSelectionOrbit : Node2D
{
    private const float BasePaddingPixels = 6.0f;

    /// <summary>
    /// How far in and out the brackets move from their base position.
    /// Lower values result in a more subtle effect,
    /// while higher values create a more pronounced breathing motion.
    /// </summary>
    private const float BreathAmplitudePixels = 1f;
    private const float BreathSpeed = 2.2f;
    private const float BracketLengthPixels = 10.0f;
    private const float LineWidth = 2.5f;
    private static readonly Color BracketColor = new(0.15f, 0.15f, 0.15f, 1f);

    private Rect2 _baseBounds;
    private bool _hasBounds;
    private float _elapsed;
    private bool _isActive;

    public override void _Ready()
    {
        ZIndex = 2;
        Visible = false;
        SetProcess(false);
        BuildBoundsFromOccluder();
    }

    public void SetActive(bool active)
    {
        _isActive = active;
        Visible = active;
        SetProcess(active);

        if (active)
        {
            _elapsed = 0f;
            if (!_hasBounds)
                BuildBoundsFromOccluder();
            QueueRedraw();
        }
    }

    public override void _Process(double delta)
    {
        if (!_isActive || !_hasBounds)
            return;

        _elapsed += (float)delta;
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (!_isActive || !_hasBounds)
            return;

        float padding = BasePaddingPixels + Mathf.Sin(_elapsed * BreathSpeed) * BreathAmplitudePixels;
        Rect2 rect = _baseBounds.Grow(padding);

        float left = rect.Position.X;
        float top = rect.Position.Y;
        float right = rect.End.X;
        float bottom = rect.End.Y;
        float arm = BracketLengthPixels;

        // Top-left
        DrawPolyline([new Vector2(left, top + arm), new Vector2(left, top), new Vector2(left + arm, top)], BracketColor, LineWidth);
        // Top-right
        DrawPolyline([new Vector2(right - arm, top), new Vector2(right, top), new Vector2(right, top + arm)], BracketColor, LineWidth);
        // Bottom-right
        DrawPolyline([new Vector2(right, bottom - arm), new Vector2(right, bottom), new Vector2(right - arm, bottom)], BracketColor, LineWidth);
        // Bottom-left
        DrawPolyline([new Vector2(left + arm, bottom), new Vector2(left, bottom), new Vector2(left, bottom - arm)], BracketColor, LineWidth);
    }

    private void BuildBoundsFromOccluder()
    {
        var occluderNode = GetParentOrNull<Node2D>()?.GetNodeOrNull<LightOccluder2D>("LightOccluder2D");
        Vector2[] rawPolygon = occluderNode?.Occluder?.Polygon;

        if (rawPolygon == null || rawPolygon.Length == 0)
        {
            _hasBounds = false;
            return;
        }

        Transform2D localTransform = occluderNode.Transform;
        Vector2 firstPoint = localTransform * rawPolygon[0];
        var bounds = new Rect2(firstPoint, Vector2.Zero);

        for (int index = 1; index < rawPolygon.Length; index++)
        {
            bounds = bounds.Expand(localTransform * rawPolygon[index]);
        }

        _baseBounds = bounds;
        _hasBounds = true;
    }
}
