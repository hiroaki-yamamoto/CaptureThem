using CaptureThem.Core.Logic;
using CaptureThem.Core.Models;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CaptureThem.Tests;

/// <summary>
/// Unit tests for <see cref="CaptureEligibilityPolicy"/>.
/// Validates cell designation, pawn designation, and AI capture work eligibility rules across all boundary conditions.
/// </summary>
[TestClass]
public class CaptureEligibilityPolicyTests
{
    private readonly CaptureEligibilityPolicy policy = new();

    private static PawnDesignationSnapshot CreateEligiblePawn() => new(
        HasHealth: true,
        IsDowned: true,
        IsPlayerFaction: false,
        IsInBed: false,
        IsPrisonerOfColony: false,
        IsHumanlike: true,
        IsShambler: false,
        HasCaptureDesignation: false);

    private static CaptureWorkEligibilitySnapshot CreateEligibleWorkTarget() => new(
        HasCapturer: true,
        IsPawn: true,
        HasHealth: true,
        IsDowned: true,
        IsSameFactionAsCapturer: false,
        IsShambler: false,
        HasCaptureDesignation: true,
        IsInBed: false,
        CanCapturerReserve: true);

    [TestMethod]
    public void CanDesignateCell_RejectsWithoutReason_WhenMapMissingOutOfBoundsOrFogged()
    {
        var eligiblePawn = CreateEligiblePawn();

        var noMap = policy.CanDesignateCell(new CellDesignationSnapshot(false, true, false, eligiblePawn));
        var outOfBounds = policy.CanDesignateCell(new CellDesignationSnapshot(true, false, false, eligiblePawn));
        var fogged = policy.CanDesignateCell(new CellDesignationSnapshot(true, true, true, eligiblePawn));

        Assert.IsFalse(noMap.Accepted);
        Assert.IsNull(noMap.ReasonKey);
        Assert.IsFalse(outOfBounds.Accepted);
        Assert.IsNull(outOfBounds.ReasonKey);
        Assert.IsFalse(fogged.Accepted);
        Assert.IsNull(fogged.ReasonKey);
    }

    [TestMethod]
    public void CanDesignateCell_RejectsWithReasonKey_WhenNoPawnOrNonHumanlikeOrShambler()
    {
        var emptyCell = policy.CanDesignateCell(new CellDesignationSnapshot(true, true, false, null));
        var animalCell = policy.CanDesignateCell(new CellDesignationSnapshot(true, true, false, CreateEligiblePawn() with { IsHumanlike = false }));
        var shamblerCell = policy.CanDesignateCell(new CellDesignationSnapshot(true, true, false, CreateEligiblePawn() with { IsShambler = true }));

        Assert.IsFalse(emptyCell.Accepted);
        Assert.AreEqual(CaptureEligibilityPolicy.MustDesignateDownedForeignPawnKey, emptyCell.ReasonKey);
        Assert.IsFalse(animalCell.Accepted);
        Assert.AreEqual(CaptureEligibilityPolicy.MustDesignateDownedForeignPawnKey, animalCell.ReasonKey);
        Assert.IsFalse(shamblerCell.Accepted);
        Assert.AreEqual(CaptureEligibilityPolicy.MustDesignateDownedForeignPawnKey, shamblerCell.ReasonKey);
    }

    [TestMethod]
    public void CanDesignateCell_Accepts_WhenCellContainsEligibleDownedForeignPawn()
    {
        var result = policy.CanDesignateCell(new CellDesignationSnapshot(true, true, false, CreateEligiblePawn()));

        Assert.IsTrue(result.Accepted);
        Assert.IsNull(result.ReasonKey);
    }

    [TestMethod]
    public void CanDesignateCell_Rejects_WhenHumanlikePawnFailsPawnDesignationRules()
    {
        var standingPawn = CreateEligiblePawn() with { IsDowned = false };

        var result = policy.CanDesignateCell(new CellDesignationSnapshot(true, true, false, standingPawn));

        Assert.IsFalse(result.Accepted);
        Assert.IsNull(result.ReasonKey);
    }

    [TestMethod]
    public void CanDesignatePawn_Accepts_WhenAllConditionsAreSatisfied()
    {
        var result = policy.CanDesignatePawn(CreateEligiblePawn());

        Assert.IsTrue(result.Accepted);
    }

    [TestMethod]
    public void CanDesignatePawn_Rejects_WhenPawnIsNullOrFailsAnyEligibilityRule()
    {
        Assert.IsFalse(policy.CanDesignatePawn(null).Accepted);
        Assert.IsFalse(policy.CanDesignatePawn(CreateEligiblePawn() with { HasCaptureDesignation = true }).Accepted);
        Assert.IsFalse(policy.CanDesignatePawn(CreateEligiblePawn() with { HasHealth = false }).Accepted);
        Assert.IsFalse(policy.CanDesignatePawn(CreateEligiblePawn() with { IsDowned = false }).Accepted);
        Assert.IsFalse(policy.CanDesignatePawn(CreateEligiblePawn() with { IsPlayerFaction = true }).Accepted);
        Assert.IsFalse(policy.CanDesignatePawn(CreateEligiblePawn() with { IsInBed = true }).Accepted);
        Assert.IsFalse(policy.CanDesignatePawn(CreateEligiblePawn() with { IsPrisonerOfColony = true }).Accepted);
        Assert.IsFalse(policy.CanDesignatePawn(CreateEligiblePawn() with { IsHumanlike = false }).Accepted);
        Assert.IsFalse(policy.CanDesignatePawn(CreateEligiblePawn() with { IsShambler = true }).Accepted);
    }

    [TestMethod]
    public void IsEligibleForCaptureWork_ReturnsTrue_WhenAllConditionsAreSatisfied()
    {
        Assert.IsTrue(policy.IsEligibleForCaptureWork(CreateEligibleWorkTarget()));
    }

    [TestMethod]
    public void IsEligibleForCaptureWork_ReturnsFalse_WhenAnyConditionFails()
    {
        Assert.IsFalse(policy.IsEligibleForCaptureWork(CreateEligibleWorkTarget() with { HasCapturer = false }));
        Assert.IsFalse(policy.IsEligibleForCaptureWork(CreateEligibleWorkTarget() with { IsPawn = false }));
        Assert.IsFalse(policy.IsEligibleForCaptureWork(CreateEligibleWorkTarget() with { HasHealth = false }));
        Assert.IsFalse(policy.IsEligibleForCaptureWork(CreateEligibleWorkTarget() with { IsDowned = false }));
        Assert.IsFalse(policy.IsEligibleForCaptureWork(CreateEligibleWorkTarget() with { IsSameFactionAsCapturer = true }));
        Assert.IsFalse(policy.IsEligibleForCaptureWork(CreateEligibleWorkTarget() with { IsShambler = true }));
        Assert.IsFalse(policy.IsEligibleForCaptureWork(CreateEligibleWorkTarget() with { HasCaptureDesignation = false }));
        Assert.IsFalse(policy.IsEligibleForCaptureWork(CreateEligibleWorkTarget() with { IsInBed = true }));
        Assert.IsFalse(policy.IsEligibleForCaptureWork(CreateEligibleWorkTarget() with { CanCapturerReserve = false }));
    }

    [TestMethod]
    public void IsEligibleForCaptureWork_WithLazyReservation_SkipsReservationCheck_WhenEarlierChecksFail()
    {
        var reserveChecked = false;
        var ineligibleTarget = CreateEligibleWorkTarget() with { IsInBed = true, CanCapturerReserve = false };

        var result = policy.IsEligibleForCaptureWork(ineligibleTarget, () =>
        {
            reserveChecked = true;
            return true;
        });

        Assert.IsFalse(result);
        Assert.IsFalse(reserveChecked);
    }

    [TestMethod]
    public void IsEligibleForCaptureWork_WithLazyReservation_EvaluatesPredicate_WhenEarlierChecksPass()
    {
        var reserveChecks = 0;
        var snapshot = CreateEligibleWorkTarget() with { CanCapturerReserve = false };

        Assert.IsTrue(policy.IsEligibleForCaptureWork(snapshot, () =>
        {
            reserveChecks++;
            return true;
        }));

        Assert.IsFalse(policy.IsEligibleForCaptureWork(snapshot, () =>
        {
            reserveChecks++;
            return false;
        }));

        Assert.AreEqual(2, reserveChecks);
    }
}
