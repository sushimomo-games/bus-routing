using Godot;

public partial class EndOfDay: Control
{
	[Export] public Label StartedLabel;
	[Export] public Label SpentLabel;
	[Export] public Label EarnedLabel;
	[Export] public Button ContinueButton;

	public override void _Ready()
	{
		StartedLabel.Text = $"Started with: ${LevelState.StartOfDayBudget}";
		SpentLabel.Text = $"Spent: ${LevelState.SpentToday}";
		EarnedLabel.Text = $"Earned: ${LevelState.EarnedToday}";
		ContinueButton.Pressed += OnContinue;
	}

	private void OnContinue()
	{
		LevelState.BeginDay();
		GetTree().ChangeSceneToFile("res://levels/middletown.tscn");
	}
}
