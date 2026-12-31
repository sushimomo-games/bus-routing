using System.Collections.Generic;
using BusRouting.Commutes;
using Godot;

namespace BusRouting.UI.LevelHud.InformationPanel;

/// <summary>
/// Renders a house's commute itinerary as a Swiss minimalist vertical transit
/// strip with square stop ticks, dashed walk/transfer connectors, solid colored
/// bus line segments, and right-aligned durations.
/// </summary>
public partial class HouseItineraryView : VBoxContainer
{
    private static readonly Color HeaderTextColor = new(0.42f, 0.45f, 0.5f, 1f);
    private static readonly Color PrimaryTextColor = new(0.12f, 0.14f, 0.18f, 1f);
    private static readonly Color SecondaryTextColor = new(0.45f, 0.48f, 0.54f, 1f);
    private static readonly Color StopBorderColor = new(0.18f, 0.21f, 0.26f, 1f);

    private VBoxContainer _stepsContainer;

    /// <inheritdoc />
    public override void _Ready()
    {
        AddThemeConstantOverride("separation", 6);
        EnsureInitialized();
    }

    /// <summary>
    /// Populates and displays the itinerary strip for the given commute.
    /// Hides the view if the commute is null or empty.
    /// </summary>
    public void ShowCommute(Commute commute)
    {
        EnsureInitialized();
        ClearSteps();

        List<ItineraryStep> steps = ItineraryDisplayModel.BuildSteps(commute);
        if (steps.Count == 0)
        {
            Visible = false;
            return;
        }

        for (int index = 0; index < steps.Count; index++)
        {
            bool isLast = index == steps.Count - 1;
            ItineraryStep previousStep = index > 0 ? steps[index - 1] : null;
            _stepsContainer.AddChild(CreateStepRow(steps[index], previousStep, isLast));
        }

        Visible = true;
    }

    /// <summary>
    /// Clears all rendered itinerary rows and hides the view.
    /// </summary>
    public void Clear()
    {
        ClearSteps();
        Visible = false;
    }

    private void EnsureInitialized()
    {
        if (_stepsContainer != null)
        {
            return;
        }

        var divider = new HSeparator();
        AddChild(divider);

        var header = new Label
        {
            Text = "ITINERARY"
        };
        header.AddThemeColorOverride("font_color", HeaderTextColor);
        header.AddThemeFontSizeOverride("font_size", 11);
        AddChild(header);

        _stepsContainer = new VBoxContainer();
        _stepsContainer.AddThemeConstantOverride("separation", 0);
        AddChild(_stepsContainer);
    }

    private void ClearSteps()
    {
        if (_stepsContainer == null)
        {
            return;
        }

        foreach (Node child in _stepsContainer.GetChildren())
        {
            child.QueueFree();
        }
    }

    private static HBoxContainer CreateStepRow(ItineraryStep step, ItineraryStep previousStep, bool isLast)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 10);

        var track = new ItineraryTrackControl(step.Kind, step.AccentColor, previousStep, isLast)
        {
            CustomMinimumSize = new Vector2(18, 42),
            SizeFlagsVertical = SizeFlags.ExpandFill
        };
        row.AddChild(track);

        var textColumn = new VBoxContainer
        {
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ShrinkCenter
        };
        textColumn.AddThemeConstantOverride("separation", 1);

        var titleLabel = new Label
        {
            Text = step.Title,
            AutowrapMode = TextServer.AutowrapMode.WordSmart
        };
        titleLabel.AddThemeColorOverride("font_color", PrimaryTextColor);
        titleLabel.AddThemeFontSizeOverride("font_size", 14);
        textColumn.AddChild(titleLabel);

        if (!string.IsNullOrEmpty(step.Subtitle))
        {
            var subtitleLabel = new Label
            {
                Text = step.Subtitle
            };
            subtitleLabel.AddThemeColorOverride("font_color", SecondaryTextColor);
            subtitleLabel.AddThemeFontSizeOverride("font_size", 12);
            textColumn.AddChild(subtitleLabel);
        }

        row.AddChild(textColumn);

        var durationLabel = new Label
        {
            Text = step.DurationText,
            HorizontalAlignment = HorizontalAlignment.Right,
            SizeFlagsVertical = SizeFlags.ShrinkCenter,
            CustomMinimumSize = new Vector2(30, 0)
        };
        durationLabel.AddThemeColorOverride("font_color", SecondaryTextColor);
        durationLabel.AddThemeFontSizeOverride("font_size", 13);
        row.AddChild(durationLabel);

        return row;
    }

    /// <summary>
    /// Draws the vertical transit track segment (square stop tick + dashed grey
    /// connector or solid 4px colored bus bar) for a single itinerary row.
    /// </summary>
    private sealed partial class ItineraryTrackControl : Control
    {
        private readonly ItineraryStepKind _kind;
        private readonly Color _accentColor;
        private readonly ItineraryStep _previousStep;
        private readonly bool _isLast;

        public ItineraryTrackControl(
            ItineraryStepKind kind,
            Color accentColor,
            ItineraryStep previousStep,
            bool isLast)
        {
            _kind = kind;
            _accentColor = accentColor;
            _previousStep = previousStep;
            _isLast = isLast;
        }

        public override void _Draw()
        {
            float centerX = Size.X * 0.5f;
            float tickSize = 8f;
            float halfTick = tickSize * 0.5f;
            float topTickCenterY = 10f;
            float bottomY = _isLast ? Size.Y - 8f : Size.Y;

            // Incoming connector from the previous row into the top of this row's square tick.
            if (_previousStep != null)
            {
                float incomingEndY = topTickCenterY - halfTick;
                if (incomingEndY > 0f)
                {
                    DrawConnector(centerX, 0f, incomingEndY, _previousStep.Kind, _previousStep.AccentColor);
                }
            }

            // Outgoing vertical connector line from top tick to bottom of this row.
            float lineStartY = topTickCenterY + halfTick;
            float lineEndY = _isLast ? bottomY - halfTick : bottomY;

            if (lineEndY > lineStartY)
            {
                DrawConnector(centerX, lineStartY, lineEndY, _kind, _accentColor);
            }

            // Top square stop tick.
            DrawSquareTick(centerX, topTickCenterY, tickSize, _kind == ItineraryStepKind.Ride, _accentColor);

            // Terminal destination square tick on the final row.
            if (_isLast)
            {
                DrawSquareTick(centerX, bottomY, tickSize, filled: false, StopBorderColor);
            }
        }

        private void DrawConnector(float centerX, float startY, float endY, ItineraryStepKind kind, Color color)
        {
            if (kind == ItineraryStepKind.Ride)
            {
                DrawRect(new Rect2(centerX - 2f, startY, 4f, endY - startY), color);
            }
            else
            {
                DrawDashedVerticalLine(centerX, startY, endY, color);
            }
        }

        private void DrawSquareTick(float centerX, float centerY, float size, bool filled, Color color)
        {
            float half = size * 0.5f;
            var rect = new Rect2(centerX - half, centerY - half, size, size);

            if (filled)
            {
                DrawRect(rect, color, filled: true);
            }
            else
            {
                DrawRect(rect, Colors.White, filled: true);
                DrawRect(rect, StopBorderColor, filled: false, width: 2f);
            }
        }

        private void DrawDashedVerticalLine(float centerX, float startY, float endY, Color color)
        {
            const float dashHeight = 4f;
            const float gapHeight = 3f;

            for (float y = startY; y < endY; y += dashHeight + gapHeight)
            {
                float segEnd = Mathf.Min(y + dashHeight, endY);
                DrawRect(new Rect2(centerX - 1f, y, 2f, segEnd - y), color, filled: true);
            }
        }
    }
}
