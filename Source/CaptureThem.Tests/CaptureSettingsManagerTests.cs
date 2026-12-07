using CaptureThem.Core.Interfaces;
using CaptureThem.Core.Logic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;

namespace CaptureThem.Tests;

/// <summary>
/// Unit tests for <see cref="CaptureSettingsManager"/>.
/// Validates default values, standalone toggling, and persistent backing store synchronization.
/// </summary>
[TestClass]
public class CaptureSettingsManagerTests
{
    [TestMethod]
    public void Defaults_MatchExpectedInitialValues_WhenNoBackingStoreExists()
    {
        var manager = new CaptureSettingsManager();

        Assert.IsTrue(manager.AutoCaptureDownedEnemiesAfterRaid);
        Assert.IsFalse(manager.AllowHaulingMechanoids);
        Assert.IsFalse(manager.AllowMedicalMechanoids);
    }

    [TestMethod]
    public void Settings_CanBeToggledInMemory_WhenNoBackingStoreExists()
    {
        var manager = new CaptureSettingsManager();

        manager.AutoCaptureDownedEnemiesAfterRaid = false;
        Assert.IsFalse(manager.AutoCaptureDownedEnemiesAfterRaid);
        manager.AutoCaptureDownedEnemiesAfterRaid = true;
        Assert.IsTrue(manager.AutoCaptureDownedEnemiesAfterRaid);

        manager.AllowHaulingMechanoids = true;
        Assert.IsTrue(manager.AllowHaulingMechanoids);
        manager.AllowHaulingMechanoids = false;
        Assert.IsFalse(manager.AllowHaulingMechanoids);

        manager.AllowMedicalMechanoids = true;
        Assert.IsTrue(manager.AllowMedicalMechanoids);
        manager.AllowMedicalMechanoids = false;
        Assert.IsFalse(manager.AllowMedicalMechanoids);
    }

    [TestMethod]
    public void Settings_ReadAndWriteThroughBackingStore_WhenAvailable()
    {
        var store = new FakeSettingsStore
        {
            AutoCaptureDownedEnemiesAfterRaid = false,
            AllowHaulingMechanoids = true,
            AllowMedicalMechanoids = false
        };

        var manager = new CaptureSettingsManager(() => store);

        Assert.IsFalse(manager.AutoCaptureDownedEnemiesAfterRaid);
        Assert.IsTrue(manager.AllowHaulingMechanoids);
        Assert.IsFalse(manager.AllowMedicalMechanoids);

        manager.AutoCaptureDownedEnemiesAfterRaid = true;
        manager.AllowHaulingMechanoids = false;
        manager.AllowMedicalMechanoids = true;

        Assert.IsTrue(store.AutoCaptureDownedEnemiesAfterRaid);
        Assert.IsFalse(store.AllowHaulingMechanoids);
        Assert.IsTrue(store.AllowMedicalMechanoids);

        // External mutations to backing store (e.g. RimWorld Mod Settings UI) must be observed immediately.
        store.AllowMedicalMechanoids = false;
        Assert.IsFalse(manager.AllowMedicalMechanoids);
    }

    [TestMethod]
    public void Settings_UsesBackingStoreOnceStoreBecomesAvailable()
    {
        var mockStore = new Mock<ICaptureSettingsStore>();
        mockStore.SetupProperty(s => s.AllowHaulingMechanoids, true);
        ICaptureSettingsStore? currentStore = null;

        var manager = new CaptureSettingsManager(() => currentStore);
        Assert.IsFalse(manager.AllowHaulingMechanoids);

        currentStore = mockStore.Object;
        Assert.IsTrue(manager.AllowHaulingMechanoids);
    }

    private sealed class FakeSettingsStore : ICaptureSettingsStore
    {
        public bool AutoCaptureDownedEnemiesAfterRaid { get; set; }
        public bool AllowHaulingMechanoids { get; set; }
        public bool AllowMedicalMechanoids { get; set; }
    }
}
