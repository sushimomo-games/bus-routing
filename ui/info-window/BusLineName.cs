using Godot;
using System;
using static BusRouting.BusLineEditing.EditorState;
using BusRouting.BusLineEditing;


namespace BusRouting.UI.Info;

public partial class BusLineName : Label
{
    public override void _Ready()
    {
        Text = $"{SelectedBusLine.ColorName} Line";
    }
}
