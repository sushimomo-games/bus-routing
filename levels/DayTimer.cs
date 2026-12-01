using Godot;

public partial class DayTimer : Node
{
	public override void _Ready() => GD.Print("DayTimer is alive");

	public override void _Process(double delta)
	{
		GD.Print($"DayTimer process {delta}");
		LevelState.TickDay((float)delta);
	}
}
