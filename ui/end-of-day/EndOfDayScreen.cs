using Godot;

public partial class EndOfDayScreen : Control
{
    public override void _Ready()
    {
        if (DayState.LastSummary == null)
        {
            GD.PushError("The end-of-day scene was opened without a day summary.");
            GetNode<Button>("Panel/VBoxContainer/ContinueButton").Disabled = true;
            return;
        }

        DaySummary summary = DayState.LastSummary;
        GetNode<Label>("Panel/VBoxContainer/TitleLabel").Text = $"Day {summary.DayNumber} Complete";
        GetNode<Label>("Panel/VBoxContainer/StartingMoneyLabel").Text =
            $"Started with: ${summary.StartingMoney}";
        GetNode<Label>("Panel/VBoxContainer/SpentLabel").Text = $"Spent: ${summary.Spent}";
        GetNode<Label>("Panel/VBoxContainer/EarnedLabel").Text =
            $"Earned for next day: ${summary.Earned}";

        GetNode<Button>("Panel/VBoxContainer/ContinueButton").Pressed += OnContinuePressed;
    }

    private void OnContinuePressed()
    {
        if (string.IsNullOrWhiteSpace(DayState.LevelScenePath))
        {
            GD.PushError("Could not resume the level because its scene path is unavailable.");
            return;
        }

        Error changeError = GetTree().ChangeSceneToFile(DayState.LevelScenePath);
        if (changeError != Error.Ok)
            GD.PushError($"Could not resume the level: {changeError}");
    }
}
