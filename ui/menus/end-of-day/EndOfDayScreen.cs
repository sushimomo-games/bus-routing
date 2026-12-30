using Godot;
using System;
using System.Linq;

/// <summary>
/// Displays the end-of-day budget ledger and city status over a softly blurred
/// view of the level. Can be shown as an in-level overlay (via
/// <see cref="ContinueRequested"/>) or opened as a standalone scene.
/// </summary>
public partial class EndOfDayScreen : Control
{
    private static ImageTexture _capturedBackdrop;
    private static float _capturedSatisfaction;
    private static int _capturedQuotasFilled;
    private static int _capturedTotalQuotas;

    /// <summary>
    /// Fired when the player clicks Continue while shown as an in-level overlay.
    /// </summary>
    public event Action ContinueRequested;

    /// <summary>
    /// Captures the level's current city status metrics (and a fallback viewport
    /// texture for standalone mode) right before completing the day.
    /// </summary>
    public static void CaptureLevelSnapshot(Node levelNode)
    {
        Image viewportImage = levelNode?.GetViewport()?.GetTexture()?.GetImage();
        _capturedBackdrop = viewportImage != null ? ImageTexture.CreateFromImage(viewportImage) : null;

        _capturedSatisfaction = LevelState.CitySatisfaction;
        _capturedTotalQuotas = LevelState.AllDestinations.Count(GodotObject.IsInstanceValid);
        _capturedQuotasFilled = LevelState.AllDestinations
            .Where(GodotObject.IsInstanceValid)
            .Count(destination =>
            {
                int commutingCount = LevelState.AllHouses.Count(
                    house => house != null && house.CurrentItinerary?.Destination == destination);
                return commutingCount >= destination.ResidentQuota;
            });
    }

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;

        TextureRect backdrop = GetNode<TextureRect>("BackdropTexture");
        if (ContinueRequested != null)
        {
            // Shown directly over the live level: let BlurOverlay blur the live
            // viewport underneath instead of drawing a static screenshot.
            backdrop.Visible = false;
        }
        else if (_capturedBackdrop != null)
        {
            backdrop.Texture = _capturedBackdrop;
        }

        Button continueButton = GetNode<Button>("Panel/VBoxContainer/FooterRow/ContinueButton");

        if (DayState.LastSummary == null)
        {
            GD.PushError("The end-of-day scene was opened without a day summary.");
            continueButton.Disabled = true;
            return;
        }

        DaySummary summary = DayState.LastSummary;
        int endingMoney = (int)summary.StartingMoney - (int)summary.Spent + (int)summary.Earned;

        GetNode<Label>("Panel/VBoxContainer/TitleLabel").Text = $"DAY {summary.DayNumber} COMPLETE";
        GetNode<Label>("Panel/VBoxContainer/Columns/BudgetColumn/StartingRow/StartingMoneyLabel").Text =
            $"${summary.StartingMoney}";
        GetNode<Label>("Panel/VBoxContainer/Columns/BudgetColumn/SpentRow/SpentLabel").Text =
            $"-${summary.Spent}";
        GetNode<Label>("Panel/VBoxContainer/Columns/BudgetColumn/EarnedRow/EarnedLabel").Text =
            $"+${summary.Earned}";
        GetNode<Label>("Panel/VBoxContainer/Columns/BudgetColumn/EndingRow/EndingMoneyLabel").Text =
            $"${endingMoney}";

        int satisfactionPercent = Mathf.RoundToInt(_capturedSatisfaction * 100f);
        GetNode<Label>("Panel/VBoxContainer/Columns/StatusColumn/SatisfactionLabel").Text =
            $"Satisfaction: {satisfactionPercent}%";
        GetNode<ProgressBar>("Panel/VBoxContainer/Columns/StatusColumn/SatisfactionBar").Value =
            satisfactionPercent;
        GetNode<Label>("Panel/VBoxContainer/Columns/StatusColumn/QuotasLabel").Text =
            $"Quotas Filled: {_capturedQuotasFilled} / {_capturedTotalQuotas}";

        continueButton.Text = $"Continue to Day {summary.DayNumber + 1}";
        continueButton.Pressed += OnContinuePressed;
    }

    private void OnContinuePressed()
    {
        if (ContinueRequested != null)
        {
            ContinueRequested.Invoke();
            return;
        }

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
