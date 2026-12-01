using Godot;

public partial class DayCounter : Label
{
	public override void _Ready()
	{
		LevelState.OnDayChanged += UpdateText;
		UpdateText(LevelState.CurrentDay);
	}

	public override void _ExitTree() => LevelState.OnDayChanged -= UpdateText;

	private void UpdateText(uint day) => Text = $"Day {day}";
}
