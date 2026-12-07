using CaptureThem.Core.Logic;
using CaptureThem.Core.Models;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CaptureThem.Tests;

/// <summary>
/// Unit tests for <see cref="ThreatAssessmentPolicy"/>.
/// Validates proximity checks, fog-of-war visibility rules, disabled threat filtering, and guard conditions.
/// </summary>
[TestClass]
public class ThreatAssessmentPolicyTests
{
    private readonly ThreatAssessmentPolicy policy = new();

    private static ThreatTargetSnapshot CreateVisibleTarget(int x = 10, int z = 10) => new(
        IsSpawned: true,
        HasMap: true,
        IsFogged: false,
        Position: new CellCoordinate(x, z));

    [TestMethod]
    public void IsDangerNear_ReturnsFalse_WhenGuardConditionsFail()
    {
        var attacker = new PotentialAttackerSnapshot(false, true, false, new CellCoordinate(10, 10));
        var attackers = new[] { attacker };

        Assert.IsFalse(policy.IsDangerNear(false, CreateVisibleTarget(), attackers, 40f));
        Assert.IsFalse(policy.IsDangerNear(true, CreateVisibleTarget() with { IsSpawned = false }, attackers, 40f));
        Assert.IsFalse(policy.IsDangerNear(true, CreateVisibleTarget() with { HasMap = false }, attackers, 40f));
        Assert.IsFalse(policy.IsDangerNear(true, CreateVisibleTarget(), null, 40f));
        Assert.IsFalse(policy.IsDangerNear(true, CreateVisibleTarget(), attackers, -1f));
    }

    [TestMethod]
    public void IsDangerNear_ReturnsTrue_WhenActiveVisibleAttackerIsWithinRadius()
    {
        var target = CreateVisibleTarget(10, 10);
        var attackers = new[]
        {
            new PotentialAttackerSnapshot(false, true, false, new CellCoordinate(50, 10)) // exact radius 40
        };

        Assert.IsTrue(policy.IsDangerNear(true, target, attackers, 40f));
    }

    [TestMethod]
    public void IsDangerNear_ReturnsFalse_WhenAttackerIsOutsideRadius()
    {
        var target = CreateVisibleTarget(10, 10);
        var attackers = new[]
        {
            new PotentialAttackerSnapshot(false, true, false, new CellCoordinate(51, 10))
        };

        Assert.IsFalse(policy.IsDangerNear(true, target, attackers, 40f));
    }

    [TestMethod]
    public void IsDangerNear_IgnoresDisabledOrUnmappedAttackers()
    {
        var target = CreateVisibleTarget(10, 10);
        var attackers = new[]
        {
            new PotentialAttackerSnapshot(IsThreatDisabled: true, HasMap: true, IsFogged: false, new CellCoordinate(10, 10)),
            new PotentialAttackerSnapshot(IsThreatDisabled: false, HasMap: false, IsFogged: false, new CellCoordinate(10, 10))
        };

        Assert.IsFalse(policy.IsDangerNear(true, target, attackers, 40f));
    }

    [TestMethod]
    public void IsDangerNear_IgnoresFoggedAttacker_WhenTargetIsNotFogged()
    {
        var target = CreateVisibleTarget(10, 10);
        var attackers = new[]
        {
            new PotentialAttackerSnapshot(IsThreatDisabled: false, HasMap: true, IsFogged: true, new CellCoordinate(12, 10))
        };

        Assert.IsFalse(policy.IsDangerNear(true, target, attackers, 40f));
    }

    [TestMethod]
    public void IsDangerNear_DetectsFoggedAttacker_WhenTargetIsAlsoFogged()
    {
        var foggedTarget = CreateVisibleTarget(10, 10) with { IsFogged = true };
        var attackers = new[]
        {
            new PotentialAttackerSnapshot(IsThreatDisabled: false, HasMap: true, IsFogged: true, new CellCoordinate(12, 10))
        };

        Assert.IsTrue(policy.IsDangerNear(true, foggedTarget, attackers, 40f));
    }

    [TestMethod]
    public void IsDangerNear_ReturnsTrue_WhenAnyQualifyingAttackerIsInRange()
    {
        var target = CreateVisibleTarget(10, 10);
        var attackers = new[]
        {
            new PotentialAttackerSnapshot(IsThreatDisabled: true, HasMap: true, IsFogged: false, new CellCoordinate(10, 10)),
            new PotentialAttackerSnapshot(IsThreatDisabled: false, HasMap: true, IsFogged: false, new CellCoordinate(100, 100)),
            new PotentialAttackerSnapshot(IsThreatDisabled: false, HasMap: true, IsFogged: false, new CellCoordinate(15, 15))
        };

        Assert.IsTrue(policy.IsDangerNear(true, target, attackers, 40f));
    }
}
