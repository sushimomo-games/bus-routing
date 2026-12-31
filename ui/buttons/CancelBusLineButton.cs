using Godot;
using BusRouting.BusLineEditing;


namespace BusRouting.UI.Buttons;

/// <summary>
/// Cancels the current bus line creation or edit session, discarding any
/// uncommitted draft changes.
/// </summary>
public partial class CancelBusLineButton : Button
{
    private void _on_pressed()
    {
        BusLineEditor.CancelBusLineEditOrCreation();
    }
}
