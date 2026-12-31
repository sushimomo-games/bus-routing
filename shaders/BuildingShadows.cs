using Godot;

namespace BusRouting.Shaders;

/// <summary>
/// Ensures the shadow shader's <see cref="Polygon2D"/> covers the full world
/// immediately from frame 0 without waiting for Camera2D transforms to settle.
/// Because <c>shadow-shader.gdshader</c> samples <c>SCREEN_UV</c>, the GPU
/// clips the quad to the viewport with no extra fragment cost.
/// </summary>
public partial class BuildingShadows : Polygon2D
{
    private const float HalfExtent = 100000f;

    public override void _Ready()
    {
        Polygon =
        [
            new Vector2(-HalfExtent, -HalfExtent),
            new Vector2(HalfExtent, -HalfExtent),
            new Vector2(HalfExtent, HalfExtent),
            new Vector2(-HalfExtent, HalfExtent)
        ];
    }
}
