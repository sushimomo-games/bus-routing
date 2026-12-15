using Godot;
using System.Collections.Generic;

/// <summary>
/// Base class for buildings (houses and workplaces) that can be serviced by bus stops.
/// Handles color modulation and outline highlighting for reachable and selected states.
/// </summary>
[Tool]
public abstract partial class Building : Node2D
{
    public static readonly Dictionary<string, Color> BuildingColorPalette = new()
    {
        { "Red", Colors.IndianRed },
        { "Blue", Colors.DeepSkyBlue },
        { "Green", Colors.ForestGreen },
        { "Yellow", Colors.Gold },
        { "White", Colors.AntiqueWhite }
    };

    private const float ReachableOutlineThickness = 4.0f;
    private const float SelectedOutlineThickness = 7.0f;
    private const float SelectionColorDarkenAmount = 0.2f;
    private const float SelectionOutlineAlpha = 0.5f;
    private const float OutlineLerpSpeed = 15f;

    private string _selectedColorName = "White";
    private BusStopDetector _busStopDetector;
    private Sprite2D _buildingSprite;
    private float _targetThickness;
    private float _currentThickness;
    private bool _isSelected;

    [Export(PropertyHint.Enum, "Red,Blue,Green,Yellow,White")]
    public string BuildingColor
    {
        get => _selectedColorName;
        set
        {
            _selectedColorName = value;
            UpdateSpriteColor();
        }
    }

    /// <summary>
    /// Whether this building is currently selected in the UI.
    /// </summary>
    public bool IsSelected => _isSelected;

    /// <summary>
    /// The building's un-dimmed palette color.
    /// </summary>
    public Color BaseColor => BuildingColorPalette.GetValueOrDefault(_selectedColorName, Colors.White);

    /// <summary>
    /// Gets the bus stop node that this building can reach.
    /// Returns null if no bus stop is currently in range.
    /// </summary>
    public virtual Node ReachableBusStop => _busStopDetector?.ReachableBusStop;

    public override void _Ready()
    {
        UpdateSpriteColor();

        if (!Engine.IsEditorHint())
        {
            _busStopDetector = GetNodeOrNull<BusStopDetector>("BusStopDetector");
            _buildingSprite = GetNodeOrNull<Sprite2D>("Sprite2D");
            if (_buildingSprite?.Material != null)
            {
                _buildingSprite.Material = (Material)_buildingSprite.Material.Duplicate();
            }
        }
    }

    public override void _Process(double delta)
    {
        if (Engine.IsEditorHint()) return;

        if (_isSelected)
        {
            ApplyOutline(SelectedOutlineThickness, GetSelectionOutlineColor());
            return;
        }

        _targetThickness = IsReachableByValidBusStop() ? ReachableOutlineThickness : 0.0f;
        _currentThickness = Mathf.Lerp(_currentThickness, _targetThickness, (float)(delta * OutlineLerpSpeed));
        ApplyOutline(_currentThickness, Colors.Black);
    }

    /// <summary>
    /// Sets whether this building is selected and updates its outline immediately.
    /// </summary>
    public void SetSelected(bool selected)
    {
        _isSelected = selected;

        if (_isSelected)
        {
            _currentThickness = SelectedOutlineThickness;
            ApplyOutline(SelectedOutlineThickness, GetSelectionOutlineColor());
        }
        else
        {
            _currentThickness = IsReachableByValidBusStop() ? ReachableOutlineThickness : 0.0f;
            ApplyOutline(_currentThickness, Colors.Black);
        }
    }

    private bool IsReachableByValidBusStop()
    {
        if (ReachableBusStop is BusStop)
        {
            return true;
        }

        if (ReachableBusStop is PreviewBusStop)
        {
            return LevelState.LevelUI?.IsValidPlacement == true;
        }

        return false;
    }

    private Color GetSelectionOutlineColor()
    {
        Color baseColor = BuildingColorPalette.GetValueOrDefault(_selectedColorName, Colors.White);
        return new Color(
            Mathf.Max(0f, baseColor.R - SelectionColorDarkenAmount),
            Mathf.Max(0f, baseColor.G - SelectionColorDarkenAmount),
            Mathf.Max(0f, baseColor.B - SelectionColorDarkenAmount),
            SelectionOutlineAlpha);
    }

    private void ApplyOutline(float thickness, Color color)
    {
        if (_buildingSprite?.Material is ShaderMaterial shaderMat)
        {
            shaderMat.SetShaderParameter("line_thickness", thickness);
            shaderMat.SetShaderParameter("line_color", color);
            shaderMat.SetShaderParameter("sprite_scale", _buildingSprite.GlobalScale);
        }
    }

    private void UpdateSpriteColor()
    {
        if (BuildingColorPalette.TryGetValue(_selectedColorName, out Color newColor))
        {
            this.Modulate = newColor;
            if (IsInsideTree())
            {
                if (_buildingSprite == null)
                {
                    _buildingSprite = GetNodeOrNull<Sprite2D>("Sprite2D");
                }
                QueueRedraw();
            }
        }
    }
}
