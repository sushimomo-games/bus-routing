using Godot;

namespace BusRouting.Buildings;

/// <summary>
/// Draws four sharp 90-degree corner brackets around a building (sized from its
/// LightOccluder2D bounds): faint static brackets on hover, and full-opacity
/// gently breathing brackets when selected.
/// </summary>
public partial class BuildingSelectionOrbit : Node2D
{
    private const float BasePaddingPixels = 6.0f;
    private const float HoverExtraPaddingPixels = 2.0f;
    private const float HoverMaxAlpha = 0.45f;
    private const float HoverFadeSpeed = 14.0f;
    private const float BreathAmplitudePixels = 2.2f;
    private const float BreathSpeed = 3.5f;
    private const float BracketLengthPixels = 10.0f;
    private const float LineWidth = 2.5f;
    private static readonly Color BracketColor = new(0.15f, 0.15f, 0.15f, 1f);

    private Rect2 _baseBounds;
    private bool _hasBounds;
    private float _elapsed;
    private float _hoverAlpha;
    private bool _isSelected;
    private bool _isHovered;

    public override void _Ready()
    {
        ZIndex = 2;
        Visible = false;
        SetProcess(false);
        BuildBoundsFromOccluder();
    }

    public void SetActive(bool active)
    {
        _isSelected = active;
        if (active)
        {
            _elapsed = 0f;
            EnsureBoundsAndStartProcessing();
        }
        else
        {
            UpdateVisibilityState();
        }
    }

    public void SetHovered(bool hovered)
    {
        if (_isHovered == hovered)
            return;

        _isHovered = hovered;
        if (hovered || _hoverAlpha > 0.01f)
        {
            EnsureBoundsAndStartProcessing();
        }
    }

    private void EnsureBoundsAndStartProcessing()
    {
        if (!_hasBounds)
            BuildBoundsFromOccluder();

        Visible = true;
        SetProcess(true);
        QueueRedraw();
    }

    private void UpdateVisibilityState()
    {
        if (!_isSelected && !_isHovered && _hoverAlpha <= 0.01f)
        {
            _hoverAlpha = 0f;
            Visible = false;
            SetProcess(false);
        }
        else
        {
            QueueRedraw();
        }
    }

    public override void _Process(double delta)
    {
        if (!_hasBounds)
            return;

        float deltaSeconds = (float)delta;

        if (_isSelected)
        {
            _elapsed += deltaSeconds;
            QueueRedraw();
            return;
        }

        float targetAlpha = _isHovered ? 1f : 0f;
        _hoverAlpha = Mathf.Lerp(_hoverAlpha, targetAlpha, Mathf.Clamp(deltaSeconds * HoverFadeSpeed, 0f, 1f));

        if (!_isHovered && _hoverAlpha <= 0.01f)
        {
            UpdateVisibilityState();
            return;
        }

        QueueRedraw();
    }

    public override void _Draw()
    {
        if (!_hasBounds)
            return;

        float padding;
        Color color;

        if (_isSelected)
        {
            padding = BasePaddingPixels + Mathf.Sin(_elapsed * BreathSpeed) * BreathAmplitudePixels;
            color = BracketColor;
        }
        else if (_hoverAlpha > 0.01f)
        {
            padding = BasePaddingPixels + (1f - _hoverAlpha) * HoverExtraPaddingPixels;
            color = new Color(BracketColor.R, BracketColor.G, BracketColor.B, _hoverAlpha * HoverMaxAlpha);
        }
        else
        {
            return;
        }

        Rect2 rect = _baseBounds.Grow(padding);

        float left = rect.Position.X;
        float top = rect.Position.Y;
        float right = rect.End.X;
        float bottom = rect.End.Y;
        float arm = BracketLengthPixels;

        // Top-left
        DrawPolyline([new Vector2(left, top + arm), new Vector2(left, top), new Vector2(left + arm, top)], color, LineWidth);
        // Top-right
        DrawPolyline([new Vector2(right - arm, top), new Vector2(right, top), new Vector2(right, top + arm)], color, LineWidth);
        // Bottom-right
        DrawPolyline([new Vector2(right, bottom - arm), new Vector2(right, bottom), new Vector2(right - arm, bottom)], color, LineWidth);
        // Bottom-left
        DrawPolyline([new Vector2(left + arm, bottom), new Vector2(left, bottom), new Vector2(left, bottom - arm)], color, LineWidth);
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
