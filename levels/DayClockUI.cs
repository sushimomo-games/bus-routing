using Godot;

/// <summary>
/// Draws the 10-minute day clock: a rotating hand, a red warning in the
/// last minute, and a press-and-hold to end the day early.
/// </summary>
public partial class DayClockUI : Control

{
	[Export] public Node2D Hand;
	[Export] public TextureRect ClockFace;
	[Export] public Color NormalColor = Colors.White;
	[Export] public Color WarningColor = Colors.Red;

	private const float HoldTime = 1.5f;
	private bool _isHolding = false;
	private float _holdElapsed = 0f;

	public override void _Ready()
	{
		LevelState.OnDayTimeChanged += UpdateClock;
		UpdateClock(LevelState.DayTime);
		GuiInput += OnClockInput;
	}

	public override void _ExitTree()
	{
		LevelState.OnDayTimeChanged -= UpdateClock;
		GuiInput -= OnClockInput;
	}

	public override void _Process(double delta)
	{
		if (!_isHolding) return;

		_holdElapsed += (float)delta;
		LevelState.HoldProgress = Mathf.Clamp(_holdElapsed / HoldTime, 0f, 1f);

		if (_holdElapsed >= HoldTime)
		{
			_isHolding = false;
			_holdElapsed = 0f;
			LevelState.HoldProgress = 0f;
			LevelState.EndDay();
		}
	}

	private void OnClockInput(InputEvent @event)
	{
		if (@event is not InputEventMouseButton mouse) return;
		if (mouse.ButtonIndex != MouseButton.Left) return;

		if (mouse.Pressed)
		{
			_isHolding = true;
			_holdElapsed = 0f;
		}
		else
		{
			// Released early: snap the hand back.
			_isHolding = false;
			_holdElapsed = 0f;
			LevelState.HoldProgress = 0f;
		}
	}

	private void UpdateClock(float _)
	{
		float sweep = LevelState.DayProgress + LevelState.HoldProgress * 2f;
		Hand.RotationDegrees = Mathf.PosMod(sweep, 1f) * 360f;
		ClockFace.Modulate = LevelState.TimeLeftInDay < 60f ? WarningColor : NormalColor;
	}
}
