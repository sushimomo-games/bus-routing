using Godot;

namespace BusRouting.Utils;

/// <summary>
/// Programmatically draws an antialiased circle (with an optional border).
/// When placed under an Area2D with a CircleShape2D named "CollisionShape2D"
/// and <see cref="SyncRadiusFromParentCollision"/> is enabled, it automatically
/// matches the physics collision radius.
/// </summary>
[Tool]
public partial class CircleVisual : Node2D
{
    private float _radius = 10f;
    private Color _fillColor = Colors.White;
    private Color _borderColor = Colors.Transparent;
    private float _borderWidth = 0f;
    private bool _antialiased = true;

    [Export]
    public float Radius
    {
        get => _radius;
        set
        {
            _radius = value;
            QueueRedraw();
        }
    }

    [Export]
    public Color FillColor
    {
        get => _fillColor;
        set
        {
            _fillColor = value;
            QueueRedraw();
        }
    }

    [Export]
    public Color BorderColor
    {
        get => _borderColor;
        set
        {
            _borderColor = value;
            QueueRedraw();
        }
    }

    [Export]
    public float BorderWidth
    {
        get => _borderWidth;
        set
        {
            _borderWidth = value;
            QueueRedraw();
        }
    }

    [Export]
    public bool Antialiased
    {
        get => _antialiased;
        set
        {
            _antialiased = value;
            QueueRedraw();
        }
    }

    [Export]
    public bool SyncRadiusFromParentCollision { get; set; } = false;

    public override void _Ready()
    {
        if (SyncRadiusFromParentCollision
            && GetParentOrNull<Area2D>()?.GetNodeOrNull<CollisionShape2D>("CollisionShape2D")?.Shape is CircleShape2D circleShape)
        {
            Radius = circleShape.Radius;
        }
        else
        {
            QueueRedraw();
        }
    }

    public override void _Draw()
    {
        DrawCircle(Vector2.Zero, _radius, _fillColor, antialiased: _antialiased);

        if (_borderWidth > 0f && _borderColor.A > 0f)
        {
            DrawArc(Vector2.Zero, _radius, 0f, Mathf.Tau, 64, _borderColor, _borderWidth, antialiased: _antialiased);
        }
    }
}
