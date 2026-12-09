using Godot;

/// <summary>
/// Keeps the shadow shader's <see cref="Polygon2D"/> aligned to the visible
/// viewport in world space so shadows cover the screen across camera pans,
/// zooms, and window resizes without manually drawing a polygon per level.
/// </summary>
public partial class BuildingShadows : Polygon2D
{
    private Transform2D _lastCanvasTransform;
    private Vector2 _lastViewportSize;
    private bool _initialized;

    public override void _Ready()
    {
        // Run after camera updates so the polygon never lags by a frame.
        ProcessPriority = 100;
        UpdatePolygonToViewport();
    }

    public override void _Process(double delta)
    {
        UpdatePolygonToViewport();
    }

    /// <summary>
    /// Maps the four viewport corners into local space whenever the camera
    /// transform or viewport size changes.
    /// </summary>
    private void UpdatePolygonToViewport()
    {
        var viewport = GetViewport();
        if (viewport == null) return;

        Transform2D canvasTransform = viewport.GetCanvasTransform();
        Vector2 viewportSize = viewport.GetVisibleRect().Size;

        if (_initialized && canvasTransform == _lastCanvasTransform && viewportSize == _lastViewportSize)
        {
            return;
        }

        _lastCanvasTransform = canvasTransform;
        _lastViewportSize = viewportSize;
        _initialized = true;

        Transform2D inverseCanvas = canvasTransform.AffineInverse();
        Vector2 topLeft = ToLocal(inverseCanvas * Vector2.Zero);
        Vector2 topRight = ToLocal(inverseCanvas * new Vector2(viewportSize.X, 0f));
        Vector2 bottomRight = ToLocal(inverseCanvas * viewportSize);
        Vector2 bottomLeft = ToLocal(inverseCanvas * new Vector2(0f, viewportSize.Y));

        Polygon = [topLeft, topRight, bottomRight, bottomLeft];
    }
}
