using Godot;
using BusRouting.BusLineEditing;
using BusRouting.Save;


namespace BusRouting.UI.Buttons;

public partial class RedoButton : TextureButton
{
    /// <summary>
    /// Redoes the last undone edit. While a line is being drawn or edited, this redoes
    /// its segment changes. Otherwise it redoes bus stop and finished bus line changes.
    /// </summary>
    private void _on_pressed()
    {
        if (BusLineEditor.BusLineInProgress != null)
        {
            if (!EditorState.DraftHistory.CanRedo) return;
            EditorState.DraftHistory.Redo();
        }
        else if (EditorState.History.CanRedo)
        {
            EditorState.History.Redo();
        }
        else
        {
            return;
        }

        SaveGame.SaveCurrentLevel();
    }

    public override void _Process(double delta)
    {
        // It chooses draft stack while drawing a line, main stack otherwise.
        var history = BusLineEditor.BusLineInProgress != null
            ? EditorState.DraftHistory
            : EditorState.History;

        Disabled = !history.CanRedo;
        Modulate = Disabled ? new Color(0.2f, 0.2f, 0.2f, 0.25f) : Colors.White;
    }
}
