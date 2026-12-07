using CaptureThem.Core.Logic;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CaptureThem.Tests;

/// <summary>
/// Unit tests for <see cref="CaptureDesignatorCoordinator"/>.
/// Validates pawn warning delegation and cell-level pawn designation filtering.
/// </summary>
[TestClass]
public class CaptureDesignatorCoordinatorTests
{
    private readonly CaptureDesignatorCoordinator coordinator = new();

    [TestMethod]
    public void DesignateThing_DesignatesWithoutWarning_WhenTargetIsNotPawn()
    {
        var thing = new FakeThing(isPawn: false, canDesignate: false);
        var warned = false;
        FakeThing? designated = null;

        coordinator.DesignateThing(
            thing,
            isPawn: false,
            warnIfAngerFaction: _ => warned = true,
            designate: t => designated = t);

        Assert.IsFalse(warned);
        Assert.AreSame(thing, designated);
    }

    [TestMethod]
    public void DesignateThing_WarnsBeforeDesignating_WhenTargetIsPawn()
    {
        var pawn = new FakeThing(isPawn: true, canDesignate: true);
        var callOrder = new List<string>();

        coordinator.DesignateThing(
            pawn,
            isPawn: true,
            warnIfAngerFaction: _ => callOrder.Add("warn"),
            designate: _ => callOrder.Add("designate"));

        CollectionAssert.AreEqual(new[] { "warn", "designate" }, callOrder);
    }

    [TestMethod]
    public void DesignateCell_HandlesNullThingListSafely()
    {
        var designatedCount = 0;

        coordinator.DesignateCell<FakeThing>(
            thingsInCell: null,
            isPawn: t => t.IsPawn,
            canDesignate: t => t.CanDesignate,
            designateThing: _ => designatedCount++);

        Assert.AreEqual(0, designatedCount);
    }

    [TestMethod]
    public void DesignateCell_DesignatesOnlyEligiblePawns()
    {
        var eligiblePawn = new FakeThing(isPawn: true, canDesignate: true);
        var ineligiblePawn = new FakeThing(isPawn: true, canDesignate: false);
        var item = new FakeThing(isPawn: false, canDesignate: true);
        var designated = new List<FakeThing>();

        coordinator.DesignateCell(
            thingsInCell: [item, ineligiblePawn, eligiblePawn],
            isPawn: t => t.IsPawn,
            canDesignate: t => t.CanDesignate,
            designateThing: designated.Add);

        CollectionAssert.AreEqual(new[] { eligiblePawn }, designated);
    }

    private sealed class FakeThing(bool isPawn, bool canDesignate)
    {
        public bool IsPawn { get; } = isPawn;
        public bool CanDesignate { get; } = canDesignate;
    }
}
