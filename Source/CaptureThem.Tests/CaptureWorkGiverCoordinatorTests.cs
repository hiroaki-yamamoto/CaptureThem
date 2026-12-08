using CaptureThem.Core.Logic;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CaptureThem.Tests;

/// <summary>
/// Unit tests for <see cref="CaptureWorkGiverCoordinator"/>.
/// Validates skip throttling, danger checks, bed lookup/reservation, notification triggers, and job creation flow.
/// </summary>
[TestClass]
public class CaptureWorkGiverCoordinatorTests
{
    private readonly CaptureWorkGiverCoordinator coordinator = new();

    [TestMethod]
    public void Constructor_ThrowsArgumentOutOfRangeException_WhenRadiusIsNegative()
    {
        Assert.ThrowsException<ArgumentOutOfRangeException>(() => new CaptureWorkGiverCoordinator(-0.1f));
    }

    [TestMethod]
    public void ShouldSkip_ReturnsTrue_WhenNoSpawnedDesignationExists()
    {
        var bedCheckCalled = false;

        var result = coordinator.ShouldSkip(
            hasSpawnedDesignation: false,
            forced: false,
            hasKnownAvailableBed: () =>
            {
                bedCheckCalled = true;
                return true;
            });

        Assert.IsTrue(result);
        Assert.IsFalse(bedCheckCalled);
    }

    [TestMethod]
    public void ShouldSkip_ReturnsFalse_WhenDesignationExistsAndBedKnownAvailable()
    {
        var result = coordinator.ShouldSkip(
            hasSpawnedDesignation: true,
            forced: false,
            hasKnownAvailableBed: () => true);

        Assert.IsFalse(result);
    }

    [TestMethod]
    public void ShouldSkip_ReturnsTrue_WhenBedKnownUnavailableAndNotForced()
    {
        var result = coordinator.ShouldSkip(
            hasSpawnedDesignation: true,
            forced: false,
            hasKnownAvailableBed: () => false);

        Assert.IsTrue(result);
    }

    [TestMethod]
    public void ShouldSkip_ReturnsFalse_AndSkipsBedCacheCheck_WhenForced()
    {
        var bedCheckCalled = false;

        var result = coordinator.ShouldSkip(
            hasSpawnedDesignation: true,
            forced: true,
            hasKnownAvailableBed: () =>
            {
                bedCheckCalled = true;
                return false;
            });

        Assert.IsFalse(result);
        Assert.IsFalse(bedCheckCalled);
    }

    [TestMethod]
    public void HasJobOnThing_ReturnsFalse_WhenTargetIsNotEligible()
    {
        var dangerChecked = false;

        var result = coordinator.HasJobOnThing<object>(
            isEligible: false,
            isDangerNear: _ =>
            {
                dangerChecked = true;
                return false;
            },
            findBed: _ => new object(),
            canReserveBed: _ => true,
            notifyNoBedAvailable: () => Assert.Fail("Should not notify when target is ineligible."));

        Assert.IsFalse(result);
        Assert.IsFalse(dangerChecked);
    }

    [TestMethod]
    public void HasJobOnThing_ReturnsFalse_WhenDangerIsNear()
    {
        var checkedRadius = 0f;
        var findBedCalled = false;

        var result = coordinator.HasJobOnThing<object>(
            isEligible: true,
            isDangerNear: r =>
            {
                checkedRadius = r;
                return true;
            },
            findBed: _ =>
            {
                findBedCalled = true;
                return new object();
            },
            canReserveBed: _ => true,
            notifyNoBedAvailable: () => Assert.Fail("Should not notify when danger is near."));

        Assert.IsFalse(result);
        Assert.AreEqual(CaptureWorkGiverCoordinator.DefaultThreatDetectionRadius, checkedRadius);
        Assert.IsFalse(findBedCalled);
    }

    [TestMethod]
    public void HasJobOnThing_ReturnsFalseAndNotifies_WhenNoBedAvailable()
    {
        var notified = false;
        bool? requestedFallback = null;

        var result = coordinator.HasJobOnThing<object>(
            isEligible: true,
            isDangerNear: _ => false,
            findBed: allowFallback =>
            {
                requestedFallback = allowFallback;
                return null;
            },
            canReserveBed: _ => true,
            notifyNoBedAvailable: () => notified = true);

        Assert.IsFalse(result);
        Assert.IsFalse(requestedFallback);
        Assert.IsTrue(notified);
    }

    [TestMethod]
    public void HasJobOnThing_ForwardsAllowFallbackFlag_WhenSpecified()
    {
        var bed = new object();
        bool? requestedFallback = null;

        var result = coordinator.HasJobOnThing(
            isEligible: true,
            isDangerNear: _ => false,
            findBed: allowFallback =>
            {
                requestedFallback = allowFallback;
                return bed;
            },
            canReserveBed: b => ReferenceEquals(b, bed),
            notifyNoBedAvailable: () => Assert.Fail("Should not notify when bed is found."),
            allowFallback: true);

        Assert.IsTrue(result);
        Assert.IsTrue(requestedFallback);
    }

    [TestMethod]
    public void HasJobOnThing_AndCreateJobOnThing_BothRejectFallbackOnlyBeds_WhenAutoScheduled()
    {
        var fallbackOnlyBed = new object();
        var cache = new PrisonerBedCache(() => 1000, throttleTicks: 250);
        var notified = false;

        object? FindBed(bool allowFallback) =>
            cache.FindBedWithFallback<object>(
                mapId: 1,
                allowFallback: allowFallback,
                searchBed: useFallback => useFallback ? fallbackOnlyBed : null);

        var hasJob = coordinator.HasJobOnThing<object>(
            isEligible: true,
            isDangerNear: _ => false,
            findBed: FindBed,
            canReserveBed: _ => true,
            notifyNoBedAvailable: () => notified = true,
            allowFallback: false);

        var createdJob = coordinator.CreateJobOnThing<object, object>(
            isPawn: true,
            findBed: FindBed,
            createJob: _ => new object(),
            allowFallback: false);

        Assert.IsFalse(hasJob);
        Assert.IsNull(createdJob);
        Assert.IsTrue(notified);
        Assert.IsFalse(cache.HasKnownAvailableBed(1));
    }

    [TestMethod]
    public void HasJobOnThing_ReturnsReservationResult_WhenBedFound()
    {
        var bed = new object();
        var notified = false;

        var canReserveResult = coordinator.HasJobOnThing(
            isEligible: true,
            isDangerNear: _ => false,
            findBed: _ => bed,
            canReserveBed: b => ReferenceEquals(b, bed),
            notifyNoBedAvailable: () => notified = true);

        var cannotReserveResult = coordinator.HasJobOnThing(
            isEligible: true,
            isDangerNear: _ => false,
            findBed: _ => bed,
            canReserveBed: _ => false,
            notifyNoBedAvailable: () => notified = true);

        Assert.IsTrue(canReserveResult);
        Assert.IsFalse(cannotReserveResult);
        Assert.IsFalse(notified);
    }

    [TestMethod]
    public void CreateJobOnThing_ReturnsNull_WhenTargetIsNotPawn()
    {
        var findBedCalled = false;

        var result = coordinator.CreateJobOnThing<object, object>(
            isPawn: false,
            findBed: _ =>
            {
                findBedCalled = true;
                return new object();
            },
            createJob: _ => new object());

        Assert.IsNull(result);
        Assert.IsFalse(findBedCalled);
    }

    [TestMethod]
    public void CreateJobOnThing_FindsPrimaryBedWithoutFallback_AndCreatesJob()
    {
        var expectedBed = new object();
        var expectedJob = new object();
        bool? requestedFallback = null;
        object? passedBed = null;

        var result = coordinator.CreateJobOnThing(
            isPawn: true,
            findBed: allowFallback =>
            {
                requestedFallback = allowFallback;
                return expectedBed;
            },
            createJob: bed =>
            {
                passedBed = bed;
                return expectedJob;
            });

        Assert.AreSame(expectedJob, result);
        Assert.IsFalse(requestedFallback);
        Assert.AreSame(expectedBed, passedBed);
    }

    [TestMethod]
    public void CreateJobOnThing_ReturnsNullWithoutInvokingCreateJob_WhenNoBedFound()
    {
        var createJobCalled = false;

        var result = coordinator.CreateJobOnThing<object, object>(
            isPawn: true,
            findBed: _ => null,
            createJob: _ =>
            {
                createJobCalled = true;
                return new object();
            });

        Assert.IsNull(result);
        Assert.IsFalse(createJobCalled);
    }

    [TestMethod]
    public void CreateJobOnThing_ForwardsAllowFallbackFlag_WhenSpecified()
    {
        var expectedBed = new object();
        var expectedJob = new object();
        bool? requestedFallback = null;

        var result = coordinator.CreateJobOnThing(
            isPawn: true,
            findBed: allowFallback =>
            {
                requestedFallback = allowFallback;
                return expectedBed;
            },
            createJob: _ => expectedJob,
            allowFallback: true);

        Assert.AreSame(expectedJob, result);
        Assert.IsTrue(requestedFallback);
    }
}
