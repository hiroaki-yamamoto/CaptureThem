using CaptureThem.Core.Interfaces;
using CaptureThem.Core.Logic;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CaptureThem.Tests;

/// <summary>
/// Unit tests for <see cref="MechanoidCaptureCoordinator{TDef, TWorkType, TPawn}"/>.
/// Validates Biotech gating, hauling/medical mechanoid detection, deduplication for dual-capable mechanoids,
/// preservation of externally added capture work, and colony mechanoid work priority synchronization.
/// </summary>
[TestClass]
public class MechanoidCaptureCoordinatorTests
{
    private const int DefaultWorkPriority = 3;

    private readonly FakeWorkType captureWorkType = new("CaptureThemCapture");
    private readonly FakeWorkType haulingWorkType = new("Hauling");
    private readonly FakeWorkType doctorWorkType = new("Doctor");

    [TestMethod]
    public void IsHaulingAndMedicalMechanoid_IdentifyCapabilitiesAccurately()
    {
        var settings = new CaptureSettingsManager();
        var coordinator = CreateCoordinator(settings, biotechActive: true);

        var lifter = CreateMechanoidDef("Mech_Lifter", haulingWorkType);
        var paramedic = CreateMechanoidDef("Mech_Paramedic", doctorWorkType);
        var dualMech = CreateMechanoidDef("Mech_Dual", haulingWorkType, doctorWorkType);
        var scyther = CreateMechanoidDef("Mech_Scyther");
        var human = CreateHumanlikeDef("Human");

        Assert.IsTrue(coordinator.IsHaulingMechanoid(lifter));
        Assert.IsFalse(coordinator.IsMedicalMechanoid(lifter));

        Assert.IsFalse(coordinator.IsHaulingMechanoid(paramedic));
        Assert.IsTrue(coordinator.IsMedicalMechanoid(paramedic));

        Assert.IsTrue(coordinator.IsHaulingMechanoid(dualMech));
        Assert.IsTrue(coordinator.IsMedicalMechanoid(dualMech));

        Assert.IsFalse(coordinator.IsHaulingMechanoid(scyther));
        Assert.IsFalse(coordinator.IsMedicalMechanoid(scyther));

        Assert.IsFalse(coordinator.IsHaulingMechanoid(human));
        Assert.IsFalse(coordinator.IsMedicalMechanoid(human));

        Assert.IsFalse(coordinator.IsHaulingMechanoid(null));
        Assert.IsFalse(coordinator.IsMedicalMechanoid(null));
    }

    [TestMethod]
    public void ShouldEnableCaptureForMechanoid_ReturnsFalse_WhenBiotechIsInactive()
    {
        var settings = new CaptureSettingsManager
        {
            AllowHaulingMechanoids = true,
            AllowMedicalMechanoids = true
        };

        var coordinator = CreateCoordinator(settings, biotechActive: false);
        var dualMech = CreateMechanoidDef("Mech_Dual", haulingWorkType, doctorWorkType);

        Assert.IsFalse(coordinator.IsBiotechActive);
        Assert.IsFalse(coordinator.ShouldEnableCaptureForMechanoid(dualMech));
    }

    [TestMethod]
    public void ApplySettings_EnablesOnlySelectedMechanoidTypes_WithoutModifyingOthers()
    {
        var settings = new CaptureSettingsManager
        {
            AllowHaulingMechanoids = true,
            AllowMedicalMechanoids = false
        };

        var lifter = CreateMechanoidDef("Mech_Lifter", haulingWorkType);
        var paramedic = CreateMechanoidDef("Mech_Paramedic", doctorWorkType);
        var scyther = CreateMechanoidDef("Mech_Scyther");
        var human = CreateHumanlikeDef("Human");

        var coordinator = CreateCoordinator(
            settings,
            biotechActive: true,
            allDefs: [lifter, paramedic, scyther, human]);

        coordinator.ApplySettings();

        Assert.AreEqual(1, lifter.EnabledWorkTypes.Count(w => w == captureWorkType));
        Assert.AreEqual(0, paramedic.EnabledWorkTypes.Count(w => w == captureWorkType));
        Assert.AreEqual(0, scyther.EnabledWorkTypes.Count(w => w == captureWorkType));
        Assert.AreEqual(0, human.EnabledWorkTypes.Count);
    }

    [TestMethod]
    public void ApplySettings_DoesNotDuplicateCaptureWork_OnDualCapableMechanoid()
    {
        var settings = new CaptureSettingsManager
        {
            AllowHaulingMechanoids = true,
            AllowMedicalMechanoids = true
        };

        var dualMech = CreateMechanoidDef("Mech_Dual", haulingWorkType, doctorWorkType);
        var coordinator = CreateCoordinator(settings, biotechActive: true, allDefs: [dualMech]);

        coordinator.ApplySettings();
        coordinator.ApplySettings();

        Assert.AreEqual(1, dualMech.EnabledWorkTypes.Count(w => w == captureWorkType));
        Assert.AreEqual(3, dualMech.EnabledWorkTypes.Count);
    }

    [TestMethod]
    public void ApplySettings_DeduplicatesPreExistingDuplicateEntries_OnDualCapableMechanoid()
    {
        var settings = new CaptureSettingsManager
        {
            AllowHaulingMechanoids = true,
            AllowMedicalMechanoids = true
        };

        var dualMech = CreateMechanoidDef("Mech_Dual", haulingWorkType, doctorWorkType, captureWorkType, captureWorkType);
        var coordinator = CreateCoordinator(settings, biotechActive: true, allDefs: [dualMech]);

        coordinator.ApplySettings();

        Assert.AreEqual(1, dualMech.EnabledWorkTypes.Count(w => w == captureWorkType));
    }

    [TestMethod]
    public void ApplySettings_KeepsDualCapableMechanoidEnabled_WhenSwitchingBetweenEligibleOptions()
    {
        var settings = new CaptureSettingsManager
        {
            AllowHaulingMechanoids = true,
            AllowMedicalMechanoids = false
        };

        var dualMech = CreateMechanoidDef("Mech_Dual", haulingWorkType, doctorWorkType);
        var coordinator = CreateCoordinator(settings, biotechActive: true, allDefs: [dualMech]);

        coordinator.ApplySettings();
        Assert.AreEqual(1, dualMech.EnabledWorkTypes.Count(w => w == captureWorkType));

        settings.AllowHaulingMechanoids = false;
        settings.AllowMedicalMechanoids = true;
        coordinator.ApplySettings();
        Assert.AreEqual(1, dualMech.EnabledWorkTypes.Count(w => w == captureWorkType));

        settings.AllowMedicalMechanoids = false;
        coordinator.ApplySettings();
        Assert.AreEqual(0, dualMech.EnabledWorkTypes.Count(w => w == captureWorkType));
    }

    [TestMethod]
    public void ApplySettings_DoesNotRemoveExternalCaptureWork_WhenNeverAddedByCoordinator()
    {
        var settings = new CaptureSettingsManager
        {
            AllowHaulingMechanoids = false,
            AllowMedicalMechanoids = false
        };

        var customMech = CreateMechanoidDef("Mech_Custom", captureWorkType);
        var coordinator = CreateCoordinator(settings, biotechActive: true, allDefs: [customMech]);

        coordinator.ApplySettings();

        Assert.AreEqual(1, customMech.EnabledWorkTypes.Count(w => w == captureWorkType));
    }

    [TestMethod]
    public void ApplySettings_DoesNothing_WhenBiotechIsInactive()
    {
        var settings = new CaptureSettingsManager
        {
            AllowHaulingMechanoids = true,
            AllowMedicalMechanoids = true
        };

        var lifter = CreateMechanoidDef("Mech_Lifter", haulingWorkType);
        var coordinator = CreateCoordinator(settings, biotechActive: false, allDefs: [lifter]);

        coordinator.ApplySettings();

        Assert.AreEqual(0, lifter.EnabledWorkTypes.Count(w => w == captureWorkType));
    }

    [TestMethod]
    public void SyncPawnWorkSettings_SafelyIgnoresInvalidOrUninitializedPawns()
    {
        var settings = new CaptureSettingsManager { AllowHaulingMechanoids = true };
        var notifyCount = 0;

        var lifter = CreateMechanoidDef("Mech_Lifter", haulingWorkType);
        var nonMech = new FakePawn(lifter, isColonyMech: false, workSettingsInitialized: true);
        var uninitializedMech = new FakePawn(lifter, isColonyMech: true, workSettingsInitialized: false);

        var coordinator = CreateCoordinator(
            settings,
            biotechActive: true,
            onNotifyDisabledWorkTypes: _ => notifyCount++);

        coordinator.SyncPawnWorkSettings(null);
        coordinator.SyncPawnWorkSettings(nonMech);
        coordinator.SyncPawnWorkSettings(uninitializedMech);

        Assert.AreEqual(0, notifyCount);
    }

    [TestMethod]
    public void SyncPawnWorkSettings_EnablesPreservesAndDisablesWorkPriority_ForColonyMechanoids()
    {
        var settings = new CaptureSettingsManager
        {
            AllowHaulingMechanoids = true,
            AllowMedicalMechanoids = false
        };

        var dualMechDef = CreateMechanoidDef("Mech_Dual", haulingWorkType, doctorWorkType);
        var pawn = new FakePawn(dualMechDef, isColonyMech: true, workSettingsInitialized: true);
        pawn.Priorities[captureWorkType] = 0;
        var notifyCount = 0;

        var coordinator = CreateCoordinator(
            settings,
            biotechActive: true,
            allDefs: [dualMechDef],
            playerPawns: [pawn],
            onNotifyDisabledWorkTypes: _ => notifyCount++);

        // Enable hauling -> adds CaptureThemCapture to def and sets default priority on pawn
        coordinator.ApplySettings();
        Assert.AreEqual(1, notifyCount);
        Assert.AreEqual(DefaultWorkPriority, pawn.Priorities[captureWorkType]);

        // Re-applying with both enabled must preserve custom priority and avoid duplication
        settings.AllowMedicalMechanoids = true;
        pawn.Priorities[captureWorkType] = 1;
        coordinator.ApplySettings();
        Assert.AreEqual(2, notifyCount);
        Assert.AreEqual(1, pawn.Priorities[captureWorkType]);
        Assert.AreEqual(1, dualMechDef.EnabledWorkTypes.Count(w => w == captureWorkType));

        // Disabling both -> removes from def and disables on pawn
        settings.AllowHaulingMechanoids = false;
        settings.AllowMedicalMechanoids = false;
        coordinator.ApplySettings();
        Assert.AreEqual(3, notifyCount);
        Assert.AreEqual(0, pawn.Priorities[captureWorkType]);
        Assert.AreEqual(0, dualMechDef.EnabledWorkTypes.Count(w => w == captureWorkType));
    }

    private MechanoidCaptureCoordinator<FakeDef, FakeWorkType, FakePawn> CreateCoordinator(
        ICaptureSettingsService settings,
        bool biotechActive,
        IEnumerable<FakeDef>? allDefs = null,
        IEnumerable<FakePawn>? playerPawns = null,
        Action<FakePawn>? onNotifyDisabledWorkTypes = null)
    {
        var defCatalog = new FakeMechanoidDefCatalog(
            biotechActive,
            captureWorkType,
            haulingWorkType,
            doctorWorkType,
            allDefs ?? Array.Empty<FakeDef>());

        var pawnWorkAdapter = new FakeMechanoidPawnWorkAdapter(
            DefaultWorkPriority,
            playerPawns ?? Array.Empty<FakePawn>(),
            onNotifyDisabledWorkTypes ?? (static _ => { }));

        return new MechanoidCaptureCoordinator<FakeDef, FakeWorkType, FakePawn>(
            settings,
            defCatalog,
            pawnWorkAdapter);
    }

    private static FakeDef CreateMechanoidDef(string name, params FakeWorkType[] enabledWorkTypes)
    {
        return new FakeDef(name, isMechanoid: true, new List<FakeWorkType>(enabledWorkTypes));
    }

    private static FakeDef CreateHumanlikeDef(string name)
    {
        return new FakeDef(name, isMechanoid: false, new List<FakeWorkType>());
    }

    private sealed class FakeMechanoidDefCatalog(
        bool isBiotechActive,
        FakeWorkType? captureWorkType,
        FakeWorkType? haulingWorkType,
        FakeWorkType? doctorWorkType,
        IEnumerable<FakeDef> allDefs) : IMechanoidDefCatalog<FakeDef, FakeWorkType>
    {
        public bool IsBiotechActive => isBiotechActive;
        public FakeWorkType? CaptureWorkType => captureWorkType;
        public FakeWorkType? HaulingWorkType => haulingWorkType;
        public FakeWorkType? DoctorWorkType => doctorWorkType;
        public IEnumerable<FakeDef> GetAllDefs() => allDefs;
        public bool IsMechanoidDef(FakeDef def) => def.IsMechanoid;
        public IList<FakeWorkType>? GetEnabledWorkTypes(FakeDef def) => def.EnabledWorkTypes;
    }

    private sealed class FakeMechanoidPawnWorkAdapter(
        int defaultWorkPriority,
        IEnumerable<FakePawn> playerPawns,
        Action<FakePawn> onNotifyDisabledWorkTypes) : IMechanoidPawnWorkAdapter<FakeDef, FakeWorkType, FakePawn>
    {
        public int DefaultWorkPriority => defaultWorkPriority;
        public IEnumerable<FakePawn> GetPlayerPawns() => playerPawns;
        public bool IsColonyMech(FakePawn pawn) => pawn.IsColonyMech;
        public bool IsWorkSettingsInitialized(FakePawn pawn) => pawn.WorkSettingsInitialized;
        public FakeDef? GetPawnDef(FakePawn pawn) => pawn.Def;
        public void NotifyDisabledWorkTypesChanged(FakePawn pawn) => onNotifyDisabledWorkTypes(pawn);
        public bool IsWorkTypeDisabled(FakePawn pawn, FakeWorkType workType) => !pawn.Def.EnabledWorkTypes.Contains(workType);
        public int GetWorkPriority(FakePawn pawn, FakeWorkType workType) => pawn.Priorities.GetValueOrDefault(workType, 0);
        public void SetWorkPriority(FakePawn pawn, FakeWorkType workType, int priority) => pawn.Priorities[workType] = priority;
        public void DisableWorkType(FakePawn pawn, FakeWorkType workType) => pawn.Priorities[workType] = 0;
    }

    private sealed class FakeWorkType(string name)
    {
        public string Name { get; } = name;
    }

    private sealed class FakeDef(string name, bool isMechanoid, List<FakeWorkType> enabledWorkTypes)
    {
        public string Name { get; } = name;
        public bool IsMechanoid { get; } = isMechanoid;
        public List<FakeWorkType> EnabledWorkTypes { get; } = enabledWorkTypes;
    }

    private sealed class FakePawn(FakeDef def, bool isColonyMech, bool workSettingsInitialized)
    {
        public FakeDef Def { get; } = def;
        public bool IsColonyMech { get; } = isColonyMech;
        public bool WorkSettingsInitialized { get; } = workSettingsInitialized;
        public Dictionary<FakeWorkType, int> Priorities { get; } = new();
    }
}
