using Godot;
using System.Collections.Generic;
using System.Linq;
using BusRouting.BusStops.Detector;
using BusRouting.BusStops;
using BusRouting.BusLineEditing;
using BusRouting.BusStops.Preview;
using BusRouting.Levels;




namespace BusRouting.Buildings;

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

    private const float ReachableOutlineThickness = 3.0f;
    private const float SelectedBusStopOutlineThickness = 5.5f;
    private const float OutlineLerpSpeed = 15f;

    private string _selectedColorName = "White";
    private BusStopDetector _busStopDetector;
    private Sprite2D _buildingSprite;
    private BuildingSelectionOrbit _selectionOrbit;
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
    /// Gets the closest bus stop node that this building can reach.
    /// Returns null if no bus stop is currently in range.
    /// </summary>
    public virtual Node ReachableBusStop => _busStopDetector?.ReachableBusStop;

    /// <summary>
    /// Gets all placed bus stops whose walk radius covers this building.
    /// Falls back to <see cref="ReachableBusStop"/> when overridden by test stubs.
    /// </summary>
    public virtual IReadOnlyList<BusStop> ReachableBusStops
    {
        get
        {
            if (_busStopDetector != null)
            {
                return _busStopDetector.GetReachableBusStops();
            }

            return ReachableBusStop is BusStop busStop ? [busStop] : [];
        }
    }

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

            _selectionOrbit = new BuildingSelectionOrbit();
            AddChild(_selectionOrbit);

            var clickArea = GetNodeOrNull<Area2D>("Area2D");
            if (clickArea != null)
            {
                clickArea.MouseEntered += OnBuildingMouseEntered;
                clickArea.MouseExited += OnBuildingMouseExited;
            }
        }
    }

    private void OnBuildingMouseEntered()
    {
        if (EditorState.CurrentBusLineCreationStep == BusLineCreationStep.NotCreating)
        {
            _selectionOrbit?.SetHovered(true);
        }
    }

    private void OnBuildingMouseExited()
    {
        _selectionOrbit?.SetHovered(false);
    }

    private const float OutlineEpsilon = 0.001f;

    public override void _Process(double delta)
    {
        if (Engine.IsEditorHint()) return;

        _targetThickness = GetReachableOutlineThickness();
        if (Mathf.Abs(_currentThickness - _targetThickness) <= OutlineEpsilon)
        {
            if (_currentThickness != _targetThickness)
            {
                _currentThickness = _targetThickness;
                ApplyOutline(_currentThickness, Colors.Black);
            }
            return;
        }

        _currentThickness = Mathf.Lerp(_currentThickness, _targetThickness, (float)(delta * OutlineLerpSpeed));
        if (Mathf.Abs(_currentThickness - _targetThickness) <= OutlineEpsilon)
        {
            _currentThickness = _targetThickness;
        }
        ApplyOutline(_currentThickness, Colors.Black);
    }

    /// <summary>
    /// Sets whether this building is selected and toggles its selection orbit animation.
    /// </summary>
    public void SetSelected(bool selected)
    {
        _isSelected = selected;
        _selectionOrbit?.SetActive(selected);
    }

    private float GetReachableOutlineThickness()
    {
        IReadOnlyList<BusStop> reachableStops = ReachableBusStops;
        if (reachableStops.Count > 0)
        {
            for (int i = 0; i < reachableStops.Count; i++)
            {
                if (reachableStops[i].IsSelected)
                {
                    return SelectedBusStopOutlineThickness;
                }
            }
            return ReachableOutlineThickness;
        }

        if (ReachableBusStop is PreviewBusStop && LevelState.LevelUI?.IsValidPlacement == true)
        {
            return ReachableOutlineThickness;
        }

        return 0.0f;
    }

    private Color GetSelectionOutlineColor()
    {
        Color baseColor = BaseColor;
        return new Color(baseColor.R, baseColor.G, baseColor.B, 1.0f);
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
