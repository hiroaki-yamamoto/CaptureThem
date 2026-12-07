using CaptureThem.Core.Logic;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CaptureThem.Tests;

/// <summary>
/// Unit tests for <see cref="PrisonerBedCache"/>.
/// Validates tick-based negative caching, expiration/eviction, invalidation, and primary/fallback search orchestration.
/// </summary>
[TestClass]
public class PrisonerBedCacheTests
{
    [TestMethod]
    public void Constructor_ValidatesArguments()
    {
        Assert.ThrowsException<ArgumentNullException>(() => new PrisonerBedCache(null!));
        Assert.ThrowsException<ArgumentOutOfRangeException>(() => new PrisonerBedCache(() => 0, throttleTicks: -1));
    }

    [TestMethod]
    public void HasKnownAvailableBed_ReturnsTrue_WhenMapIdIsNullOrUncached()
    {
        var cache = new PrisonerBedCache(() => 1000);

        Assert.IsTrue(cache.HasKnownAvailableBed(null));
        Assert.IsTrue(cache.HasKnownAvailableBed(1));
    }

    [TestMethod]
    public void HasKnownAvailableBed_ReturnsFalse_WhenWithinThrottlePeriod()
    {
        var currentTick = 1000;
        var cache = new PrisonerBedCache(() => currentTick, throttleTicks: 250);

        cache.RegisterNoBedFound(1);

        currentTick = 1249; // 1000 + 249 < 1250
        Assert.IsFalse(cache.HasKnownAvailableBed(1));
    }

    [TestMethod]
    public void HasKnownAvailableBed_ReturnsTrueAndEvictsEntry_WhenThrottleExpires()
    {
        var currentTick = 1000;
        var cache = new PrisonerBedCache(() => currentTick, throttleTicks: 250);

        cache.RegisterNoBedFound(1);

        currentTick = 1250; // exact expiry boundary
        Assert.IsTrue(cache.HasKnownAvailableBed(1));

        // Even if clock is inspected again, evicted entry remains absent
        currentTick = 1100;
        Assert.IsTrue(cache.HasKnownAvailableBed(1));
    }

    [TestMethod]
    public void Invalidate_ClearsCacheForSpecificMap()
    {
        var cache = new PrisonerBedCache(() => 1000, throttleTicks: 250);

        cache.RegisterNoBedFound(1);
        cache.RegisterNoBedFound(2);

        cache.Invalidate(1);

        Assert.IsTrue(cache.HasKnownAvailableBed(1));
        Assert.IsFalse(cache.HasKnownAvailableBed(2));
    }

    [TestMethod]
    public void Invalidate_ClearsCacheForAllMaps_WhenMapIdIsNull()
    {
        var cache = new PrisonerBedCache(() => 1000, throttleTicks: 250);

        cache.RegisterNoBedFound(1);
        cache.RegisterNoBedFound(2);

        cache.Invalidate(null);

        Assert.IsTrue(cache.HasKnownAvailableBed(1));
        Assert.IsTrue(cache.HasKnownAvailableBed(2));
    }

    [TestMethod]
    public void FindBedWithFallback_ReturnsPrimaryBed_WithoutInvokingFallback_AndClearsNegativeCache()
    {
        var cache = new PrisonerBedCache(() => 1000, throttleTicks: 250);
        cache.RegisterNoBedFound(1);

        var primaryBed = new object();
        var fallbackCalls = 0;

        var found = cache.FindBedWithFallback<object>(1, allowFallback: true, useFallback =>
        {
            if (useFallback)
            {
                fallbackCalls++;
                return null;
            }

            return primaryBed;
        });

        Assert.AreSame(primaryBed, found);
        Assert.AreEqual(0, fallbackCalls);
        Assert.IsTrue(cache.HasKnownAvailableBed(1));
    }

    [TestMethod]
    public void FindBedWithFallback_UsesFallback_WhenPrimaryFailsAndFallbackAllowed()
    {
        var cache = new PrisonerBedCache(() => 1000, throttleTicks: 250);
        var fallbackBed = new object();
        var calls = new List<bool>();

        var found = cache.FindBedWithFallback<object>(1, allowFallback: true, useFallback =>
        {
            calls.Add(useFallback);
            return useFallback ? fallbackBed : null;
        });

        Assert.AreSame(fallbackBed, found);
        CollectionAssert.AreEqual(new[] { false, true }, calls);
        Assert.IsTrue(cache.HasKnownAvailableBed(1));
    }

    [TestMethod]
    public void FindBedWithFallback_RegistersNoBedFound_WhenSearchReturnsNull()
    {
        var cache = new PrisonerBedCache(() => 1000, throttleTicks: 250);
        var calls = new List<bool>();

        var found = cache.FindBedWithFallback<object>(1, allowFallback: true, useFallback =>
        {
            calls.Add(useFallback);
            return null;
        });

        Assert.IsNull(found);
        CollectionAssert.AreEqual(new[] { false, true }, calls);
        Assert.IsFalse(cache.HasKnownAvailableBed(1));
    }

    [TestMethod]
    public void FindBedWithFallback_SkipsFallback_WhenAllowFallbackIsFalse()
    {
        var cache = new PrisonerBedCache(() => 1000, throttleTicks: 250);
        var calls = new List<bool>();

        var found = cache.FindBedWithFallback<object>(1, allowFallback: false, useFallback =>
        {
            calls.Add(useFallback);
            return null;
        });

        Assert.IsNull(found);
        CollectionAssert.AreEqual(new[] { false }, calls);
        Assert.IsFalse(cache.HasKnownAvailableBed(1));
    }

    [TestMethod]
    public void HasKnownAvailableBed_EvictsEntryAndReturnsTrue_WhenTickMovesBackward()
    {
        var currentTick = 500_000;
        var cache = new PrisonerBedCache(() => currentTick, throttleTicks: 250);

        cache.RegisterNoBedFound(1);
        Assert.IsFalse(cache.HasKnownAvailableBed(1));

        // Simulate loading an earlier save file whose game tick is lower than the recorded tick
        currentTick = 10_000;
        Assert.IsTrue(cache.HasKnownAvailableBed(1));

        // Entry was evicted, so advancing forward remains unthrottled
        currentTick = 500_100;
        Assert.IsTrue(cache.HasKnownAvailableBed(1));
    }

    [TestMethod]
    public void HasKnownAvailableBed_HandlesIntMaxTickWithoutOverflow()
    {
        var currentTick = int.MaxValue - 10;
        var cache = new PrisonerBedCache(() => currentTick, throttleTicks: 250);

        cache.RegisterNoBedFound(1);
        Assert.IsFalse(cache.HasKnownAvailableBed(1));

        currentTick = int.MaxValue;
        Assert.IsFalse(cache.HasKnownAvailableBed(1));
    }
}
