using Godot;
using static BusRouting.BusLineEditing.EditorState;
using static BusRouting.BusLineEditing.BusLineCreationStep;
using static BusRouting.BusLineEditing.BusLineEditor;
using BusRouting.BusLineEditing;


namespace BusRouting.UI.Buttons;

public partial class EndBusLineButton : Button
{
    private void _on_pressed()
    {
        if (CurrentBusLineCreationStep == AddingFirstStop)
        {
            BusLineEditor.ResetState();
            return;
        }

        if (BusLineEditor.IsInEditingMode)
        {
            FinalizeBusLineEdit();
        }
        else
        {
            FinalizeBusLineCreation();
        }
    }
}
