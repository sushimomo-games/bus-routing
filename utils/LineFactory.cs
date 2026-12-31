using Godot;
using System;

namespace BusRouting.Utils;

/// <summary>
/// For ease of creating new Line2D objects. Godot does not have a built-in
/// method for creating a Line2D with a single point, so this class provides
/// that functionality.
/// </summary>
public static class LineFactory
{
    /// <summary>
    /// Creates a new Line2D object with a single point at the given position.
    /// </summary>
    /// <param name="position">The position of the single point.</param>
    /// <returns>The created Line2D object.</returns>
    public static Line2D CreateLineAt(Vector2 position)
    {
        var line = new Line2D();
        line.AddPoint(position);
        return line;
    }
}