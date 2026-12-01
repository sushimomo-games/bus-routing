using Godot;

public partial class DayTimer : Node
{
	

	public override void _Process(double delta)
	{
		
		LevelState.TickDay((float)delta);
	}
}
