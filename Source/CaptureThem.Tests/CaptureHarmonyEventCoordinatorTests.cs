using CaptureThem.Core.Logic;
using CaptureThem.Core.Models;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CaptureThem.Tests;

/// <summary>
/// Unit tests for <see cref="CaptureHarmonyEventCoordinator"/>.
/// Validates guest status transition handling and post-load work settings synchronization gating.
/// </summary>
[TestClass]
public class CaptureHarmonyEventCoordinatorTests
{
    private readonly CaptureHarmonyEventCoordinator coordinator = new();

    [TestMethod]
    public void HandleGuestStatusChanged_RemovesDesignation_WhenStatusIsPrisoner()
    {
        var removedCount = 0;
        var invalidatedCount = 0;

        coordinator.HandleGuestStatusChanged(
            CaptureGuestStatus.Prisoner,
            removeDesignation: () => removedCount++,
            invalidateBedCache: () => invalidatedCount++);

        Assert.AreEqual(1, removedCount);
        Assert.AreEqual(0, invalidatedCount);
    }

    [TestMethod]
    public void HandleGuestStatusChanged_InvalidatesBedCache_WhenStatusIsNotPrisoner()
    {
        var removedCount = 0;
        var invalidatedCount = 0;

        coordinator.HandleGuestStatusChanged(
            CaptureGuestStatus.Slave,
            removeDesignation: () => removedCount++,
            invalidateBedCache: () => invalidatedCount++);

        coordinator.HandleGuestStatusChanged(
            CaptureGuestStatus.Guest,
            removeDesignation: () => removedCount++,
            invalidateBedCache: () => invalidatedCount++);

        Assert.AreEqual(0, removedCount);
        Assert.AreEqual(2, invalidatedCount);
    }

    [TestMethod]
    public void HandleWorkSettingsExposeData_SyncsOnlyWhenPostLoadInitAndPawnPresent()
    {
        var syncCount = 0;

        coordinator.HandleWorkSettingsExposeData(isPostLoadInit: false, hasPawn: true, syncPawnWorkSettings: () => syncCount++);
        coordinator.HandleWorkSettingsExposeData(isPostLoadInit: true, hasPawn: false, syncPawnWorkSettings: () => syncCount++);
        coordinator.HandleWorkSettingsExposeData(isPostLoadInit: false, hasPawn: false, syncPawnWorkSettings: () => syncCount++);
        Assert.AreEqual(0, syncCount);

        coordinator.HandleWorkSettingsExposeData(isPostLoadInit: true, hasPawn: true, syncPawnWorkSettings: () => syncCount++);
        Assert.AreEqual(1, syncCount);
    }
}
