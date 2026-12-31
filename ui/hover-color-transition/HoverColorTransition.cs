using Godot;

namespace BusRouting.UI.HoverColorTransition;

/// <summary>
/// Smoothly lerps a parent <see cref="Button"/>'s background color between its
/// normal and hover <see cref="StyleBoxFlat"/> colors on hover/unhover.
/// Attach as a child of any Button that uses StyleBoxFlat overrides.
/// </summary>
public partial class HoverColorTransition : Node
{
    [Export]
    public float TransitionDurationSeconds { get; set; } = 0.15f;

    private Button _button;
    private StyleBoxFlat _liveStyle;
    private Color _normalColor;
    private Color _hoverColor;
    private Tween _activeTween;

    public override void _Ready()
    {
        _button = GetParentOrNull<Button>();
        if (_button == null)
            return;

        if (_button.GetThemeStylebox("normal") is not StyleBoxFlat normalStyle)
            return;

        _normalColor = normalStyle.BgColor;
        _hoverColor = _button.GetThemeStylebox("hover") is StyleBoxFlat hoverStyle
            ? hoverStyle.BgColor
            : _normalColor.Darkened(0.1f);

        _liveStyle = (StyleBoxFlat)normalStyle.Duplicate();
        _button.AddThemeStyleboxOverride("normal", _liveStyle);
        _button.AddThemeStyleboxOverride("hover", _liveStyle);
        _button.AddThemeStyleboxOverride("pressed", _liveStyle);

        _button.MouseEntered += OnHoverStarted;
        _button.MouseExited += OnHoverEnded;
        _button.FocusEntered += OnHoverStarted;
        _button.FocusExited += OnHoverEnded;
    }

    private void OnHoverStarted() => TweenBackgroundColor(_hoverColor);

    private void OnHoverEnded() => TweenBackgroundColor(_normalColor);

    private void TweenBackgroundColor(Color targetColor)
    {
        if (_liveStyle == null)
            return;

        if (_activeTween != null && GodotObject.IsInstanceValid(_activeTween))
            _activeTween.Kill();

        _activeTween = CreateTween();
        _activeTween.TweenProperty(_liveStyle, "bg_color", targetColor, TransitionDurationSeconds)
            .SetTrans(Tween.TransitionType.Sine)
            .SetEase(Tween.EaseType.Out);
    }
}
