using CaptureThem.Core.Models;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CaptureThem.Tests;

/// <summary>
/// Unit tests for <see cref="CellCoordinate"/>.
/// Validates horizontal distance checks, boundary inclusivity, negative radius rejection, and overflow safety.
/// </summary>
[TestClass]
public class CellCoordinateTests
{
    [TestMethod]
    public void IsWithinHorizontalDistance_ReturnsTrue_WhenWithinOrOnRadiusBoundary()
    {
        var origin = new CellCoordinate(10, 20);

        Assert.IsTrue(origin.IsWithinHorizontalDistance(new CellCoordinate(10, 20), 0f));
        Assert.IsTrue(origin.IsWithinHorizontalDistance(new CellCoordinate(13, 24), 5f)); // 3-4-5 triangle, exact boundary
        Assert.IsTrue(origin.IsWithinHorizontalDistance(new CellCoordinate(12, 22), 5f));
    }

    [TestMethod]
    public void IsWithinHorizontalDistance_ReturnsFalse_WhenOutsideRadiusOrNegativeRadius()
    {
        var origin = new CellCoordinate(10, 20);

        Assert.IsFalse(origin.IsWithinHorizontalDistance(new CellCoordinate(14, 24), 5f));
        Assert.IsFalse(origin.IsWithinHorizontalDistance(origin, -1f));
    }

    [TestMethod]
    public void IsWithinHorizontalDistance_HandlesLargeCoordinatesWithoutOverflow()
    {
        var a = new CellCoordinate(0, 0);
        var b = new CellCoordinate(100_000, 0);

        Assert.IsFalse(a.IsWithinHorizontalDistance(b, 40f));
        Assert.IsTrue(a.IsWithinHorizontalDistance(b, 100_000f));
    }
}
