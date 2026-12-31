namespace BusRouting.Utils.Constants;

/// <summary>
/// Holds constant paths used throughout the project.
/// Using these constants avoids needing to change hardcoded path strings
/// in multiple files in the case the paths change.
/// </summary>
public static class Path
{
    // Scenes
    public const string BusStopScene = "res://bus-stop/bus-stop.tscn";
    public const string InfoPopupScene = "res://ui/info-popup/info-popup.tscn";
    public const string InfoWindowScene = "res://ui/info-window/info-window.tscn";
    public const string PreviewBusStopScene = "res://bus-stop/preview/preview-bus-stop.tscn";
    public const string RoadEdgeScene = "res://road/edge/road-edge.tscn";
    public const string IntersectionScene = "res://road/intersection/intersection-node.tscn";
    public const string HouseScene = "res://buildings/house/house.tscn";
    public const string DestinationScene = "res://buildings/destination/destination.tscn";
    public const string EndOfDayScene = "res://ui/menus/end-of-day/end-of-day.tscn";
    public const string LevelUIScene = "res://ui/level-ui/level-ui.tscn";
    public const string MainMenuScene = "res://ui/menus/main-menu/main-menu.tscn";
    public const string DefaultLevelScene = "uid://c8x7p2l5nak1";

    // Nodes
    public const string ErrorMessageNode = "CanvasLayer/LevelUI/ErrorMessage";
    public const string BusLineListNode = "CanvasLayer/LevelUI/BusLinesListContainer/BusLineList";
    public const string LineEditorBannerNode = "CanvasLayer/LevelUI/LineEditorBanner";
    public const string LineEditorStatusLabelNode = "CanvasLayer/LevelUI/LineEditorBanner/HBoxContainer/LineEditorStatusLabel";
    public const string EndBusLineButtonNode = "CanvasLayer/LevelUI/LineEditorBanner/HBoxContainer/EndBusLineButton";
    public const string DayClockNode = "CanvasLayer/LevelUI/LevelInfoContainer/DayClock";
}