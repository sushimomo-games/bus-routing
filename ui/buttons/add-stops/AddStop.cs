using Godot;
using System;

namespace BusRouting.UI.Buttons.AddStops;

public partial class AddStop : Control
{
    public override Variant _GetDragData(Vector2 position)
    {
        return "BusStop";
    }
}
