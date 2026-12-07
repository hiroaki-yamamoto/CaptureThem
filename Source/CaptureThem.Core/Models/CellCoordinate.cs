namespace CaptureThem.Core.Models;

/// <summary>
/// Represents a 2D map cell coordinate on the horizontal (X, Z) plane.
/// </summary>
/// <param name="X">The horizontal X coordinate.</param>
/// <param name="Z">The horizontal Z coordinate.</param>
public readonly record struct CellCoordinate(int X, int Z)
{
    /// <summary>
    /// Determines whether another coordinate lies within the specified horizontal Euclidean radius.
    /// </summary>
    /// <param name="other">The coordinate to compare against.</param>
    /// <param name="radius">The maximum horizontal distance (inclusive).</param>
    /// <returns><c>true</c> if <paramref name="radius"/> is non-negative and the horizontal distance does not exceed <paramref name="radius"/>; otherwise, <c>false</c>.</returns>
    /// <remarks>
    /// <b>Time Complexity:</b> O(1).
    /// <b>Space Complexity:</b> O(1).
    /// Uses squared distance comparison to avoid square-root overhead and double precision to prevent integer overflow.
    /// </remarks>
    public bool IsWithinHorizontalDistance(CellCoordinate other, float radius)
    {
        if (radius < 0f)
        {
            return false;
        }

        double dx = X - other.X;
        double dz = Z - other.Z;
        return (dx * dx) + (dz * dz) <= (double)radius * radius;
    }
}
