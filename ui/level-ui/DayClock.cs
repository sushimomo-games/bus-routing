using Godot;
using System;
using BusRouting.Levels;


namespace BusRouting.UI.LevelHud;

public partial class DayClock : Control
{
    private bool _isHolding;
    private double _holdElapsed;

    public event Action DayEndRequested;

    public void UpdateDayLabel()
    {
        GetNode<Label>("../DayLabel").Text = $"Day {DayState.CurrentDay}";
        QueueRedraw();
    }

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Stop;
        MouseDefaultCursorShape = CursorShape.PointingHand;
        TooltipText = "Click and hold for 1.5 seconds to end the day early.";
    }

    public override void _GuiInput(InputEvent @event)
    {
        if (@event is InputEventMouseButton mouseEvent
            && mouseEvent.ButtonIndex == MouseButton.Left
            && mouseEvent.Pressed
            && DayState.IsDayActive)
        {
            _isHolding = true;
            _holdElapsed = 0;
            AcceptEvent();
        }
    }

    public override void _Input(InputEvent @event)
    {
        if (_isHolding && @event is InputEventMouseButton mouseEvent
            && mouseEvent.ButtonIndex == MouseButton.Left
            && !mouseEvent.Pressed)
        {
            _isHolding = false;
            _holdElapsed = 0;
            QueueRedraw();
        }
    }

    public override void _Process(double delta)
    {
        if (_isHolding)
        {
            if (!Input.IsMouseButtonPressed(MouseButton.Left))
            {
                _isHolding = false;
                _holdElapsed = 0;
            }
            else
            {
                _holdElapsed += delta;
                if (_holdElapsed >= DayState.EarlyEndHoldSeconds)
                {
                    _isHolding = false;
                    _holdElapsed = 0;
                    DayEndRequested?.Invoke();
                }
            }
        }

        QueueRedraw();
    }

    public override void _Draw()
    {
        Vector2 center = Size / 2;
        float radius = Mathf.Min(Size.X, Size.Y) / 2 - 2;
        bool isUrgent = DayState.IsDayActive
            && DayState.DayLengthSeconds - DayState.ElapsedSeconds <= 60;
        Color clockColor = isUrgent ? Colors.Red : Colors.Black;

        DrawArc(center, radius, 0, Mathf.Tau, 32, clockColor, 2);
        DrawLine(
            center + new Vector2(0, -radius * 0.72f),
            center + new Vector2(0, -radius * 0.52f),
            clockColor,
            2);
        DrawLine(
            center + new Vector2(radius * 0.52f, 0),
            center + new Vector2(radius * 0.72f, 0),
            clockColor,
            2);
        DrawLine(
            center + new Vector2(0, radius * 0.52f),
            center + new Vector2(0, radius * 0.72f),
            clockColor,
            2);
        DrawLine(
            center + new Vector2(-radius * 0.72f, 0),
            center + new Vector2(-radius * 0.52f, 0),
            clockColor,
            2);

        float progress = (float)(DayState.ElapsedSeconds / DayState.DayLengthSeconds);
        if (_isHolding)
        {
            float holdProgress = (float)(_holdElapsed / DayState.EarlyEndHoldSeconds);
            progress += (1 - progress) * holdProgress;
        }

        float angle = -Mathf.Pi / 2 + progress * Mathf.Tau;
        Vector2 handEnd = center + Vector2.FromAngle(angle) * radius * 0.68f;
        DrawLine(center, handEnd, clockColor, 2.5f, true);
        DrawCircle(center, 2.5f, clockColor);
    }
}
