using System.Reflection;
using System.Runtime.CompilerServices;
using CaptureThem.Interfaces;
using CaptureThem.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using RimWorld;
using Verse;

namespace CaptureThem.Tests;

/// <summary>
/// Unit tests for <see cref="MechanoidCaptureService"/>.
/// Validates Biotech gating, hauling/medical mechanoid detection, deduplication for dual-capable mechanoids,
/// and runtime/post-load work settings synchronization.
/// </summary>
[TestClass]
public class MechanoidCaptureServiceTests
{
    private readonly WorkTypeDef captureWorkType = new() { defName = "CaptureThemCapture", alwaysStartActive = true };
    private readonly WorkTypeDef haulingWorkType = new() { defName = "Hauling" };
    private readonly WorkTypeDef doctorWorkType = new() { defName = "Doctor" };

    [TestCleanup]
    public void Cleanup()
    {
        CaptureThemServices.ResetToDefaults();
    }

    [TestMethod]
    public void IsHaulingAndMedicalMechanoid_IdentifyCapabilitiesAccurately()
    {
        var settings = new CaptureSettingsService();
        var service = CreateService(settings, biotechActive: true);

        var lifter = CreateMechanoidDef("Mech_Lifter", haulingWorkType);
        var paramedic = CreateMechanoidDef("Mech_Paramedic", doctorWorkType);
        var dualMech = CreateMechanoidDef("Mech_Dual", haulingWorkType, doctorWorkType);
        var scyther = CreateMechanoidDef("Mech_Scyther");
        var human = CreateHumanlikeDef("Human");

        Assert.IsTrue(service.IsHaulingMechanoid(lifter));
        Assert.IsFalse(service.IsMedicalMechanoid(lifter));

        Assert.IsFalse(service.IsHaulingMechanoid(paramedic));
        Assert.IsTrue(service.IsMedicalMechanoid(paramedic));

        Assert.IsTrue(service.IsHaulingMechanoid(dualMech));
        Assert.IsTrue(service.IsMedicalMechanoid(dualMech));

        Assert.IsFalse(service.IsHaulingMechanoid(scyther));
        Assert.IsFalse(service.IsMedicalMechanoid(scyther));

        Assert.IsFalse(service.IsHaulingMechanoid(human));
        Assert.IsFalse(service.IsMedicalMechanoid(human));

        Assert.IsFalse(service.IsHaulingMechanoid(null));
        Assert.IsFalse(service.IsMedicalMechanoid(null));
    }

    [TestMethod]
    public void ShouldEnableCaptureForMechanoid_ReturnsFalse_WhenBiotechIsInactive()
    {
        var settings = new CaptureSettingsService
        {
            AllowHaulingMechanoids = true,
            AllowMedicalMechanoids = true
        };
        var service = CreateService(settings, biotechActive: false);
        var dualMech = CreateMechanoidDef("Mech_Dual", haulingWorkType, doctorWorkType);

        Assert.IsFalse(service.IsBiotechActive);
        Assert.IsFalse(service.ShouldEnableCaptureForMechanoid(dualMech));
    }

    [TestMethod]
    public void ApplySettings_EnablesOnlySelectedMechanoidTypes_WithoutModifyingOthers()
    {
        var settings = new CaptureSettingsService
        {
            AllowHaulingMechanoids = true,
            AllowMedicalMechanoids = false
        };

        var lifter = CreateMechanoidDef("Mech_Lifter", haulingWorkType);
        var paramedic = CreateMechanoidDef("Mech_Paramedic", doctorWorkType);
        var scyther = CreateMechanoidDef("Mech_Scyther");
        var human = CreateHumanlikeDef("Human");

        var service = CreateService(
            settings,
            biotechActive: true,
            allDefs: [lifter, paramedic, scyther, human]);

        service.ApplySettings();

        Assert.AreEqual(1, lifter.race.mechEnabledWorkTypes.Count(w => w == captureWorkType));
        Assert.AreEqual(0, paramedic.race.mechEnabledWorkTypes.Count(w => w == captureWorkType));
        Assert.AreEqual(0, scyther.race.mechEnabledWorkTypes.Count(w => w == captureWorkType));
        Assert.AreEqual(0, human.race.mechEnabledWorkTypes.Count);
    }

    [TestMethod]
    public void ApplySettings_DoesNotDuplicateCaptureWork_OnDualCapableMechanoid()
    {
        var settings = new CaptureSettingsService
        {
            AllowHaulingMechanoids = true,
            AllowMedicalMechanoids = true
        };

        var dualMech = CreateMechanoidDef("Mech_Dual", haulingWorkType, doctorWorkType);
        var service = CreateService(settings, biotechActive: true, allDefs: [dualMech]);

        service.ApplySettings();
        service.ApplySettings();

        Assert.AreEqual(1, dualMech.race.mechEnabledWorkTypes.Count(w => w == captureWorkType));
        Assert.AreEqual(3, dualMech.race.mechEnabledWorkTypes.Count);
    }

    [TestMethod]
    public void ApplySettings_DeduplicatesPreExistingDuplicateEntries_OnDualCapableMechanoid()
    {
        var settings = new CaptureSettingsService
        {
            AllowHaulingMechanoids = true,
            AllowMedicalMechanoids = true
        };

        var dualMech = CreateMechanoidDef("Mech_Dual", haulingWorkType, doctorWorkType, captureWorkType, captureWorkType);
        var service = CreateService(settings, biotechActive: true, allDefs: [dualMech]);

        service.ApplySettings();

        Assert.AreEqual(1, dualMech.race.mechEnabledWorkTypes.Count(w => w == captureWorkType));
    }

    [TestMethod]
    public void ApplySettings_KeepsDualCapableMechanoidEnabled_WhenOnlyOneOptionIsEnabled()
    {
        var settings = new CaptureSettingsService
        {
            AllowHaulingMechanoids = true,
            AllowMedicalMechanoids = false
        };

        var dualMech = CreateMechanoidDef("Mech_Dual", haulingWorkType, doctorWorkType);
        var service = CreateService(settings, biotechActive: true, allDefs: [dualMech]);

        service.ApplySettings();
        Assert.AreEqual(1, dualMech.race.mechEnabledWorkTypes.Count(w => w == captureWorkType));

        settings.AllowHaulingMechanoids = false;
        settings.AllowMedicalMechanoids = true;
        service.ApplySettings();
        Assert.AreEqual(1, dualMech.race.mechEnabledWorkTypes.Count(w => w == captureWorkType));

        settings.AllowMedicalMechanoids = false;
        service.ApplySettings();
        Assert.AreEqual(0, dualMech.race.mechEnabledWorkTypes.Count(w => w == captureWorkType));
    }

    [TestMethod]
    public void ApplySettings_DoesNotRemoveExternalCaptureWork_WhenNeverAddedByService()
    {
        var settings = new CaptureSettingsService
        {
            AllowHaulingMechanoids = false,
            AllowMedicalMechanoids = false
        };

        var customMech = CreateMechanoidDef("Mech_Custom", captureWorkType);
        var service = CreateService(settings, biotechActive: true, allDefs: [customMech]);

        service.ApplySettings();

        Assert.AreEqual(1, customMech.race.mechEnabledWorkTypes.Count(w => w == captureWorkType));
    }

    [TestMethod]
    public void ApplySettings_DoesNothing_WhenBiotechIsInactive()
    {
        var settings = new CaptureSettingsService
        {
            AllowHaulingMechanoids = true,
            AllowMedicalMechanoids = true
        };

        var lifter = CreateMechanoidDef("Mech_Lifter", haulingWorkType);
        var service = CreateService(settings, biotechActive: false, allDefs: [lifter]);

        service.ApplySettings();

        Assert.AreEqual(0, lifter.race.mechEnabledWorkTypes.Count(w => w == captureWorkType));
    }

    [TestMethod]
    public void SyncPawnWorkSettings_SafelyIgnoresInvalidOrUninitializedPawns()
    {
        var settings = new CaptureSettingsService { AllowHaulingMechanoids = true };
        var service = CreateService(settings, biotechActive: true);

        service.SyncPawnWorkSettings(null);

        var nonMech = new Pawn();
        service.SyncPawnWorkSettings(nonMech);

        var uninitializedMech = new Pawn();
        var mechService = CreateService(settings, biotechActive: true, isColonyMech: _ => true);
        mechService.SyncPawnWorkSettings(uninitializedMech);
    }

    [TestMethod]
    public void SyncPawnWorkSettings_EnablesAndDisablesWorkPriority_ForColonyMechanoids()
    {
        EnsureWorkTypeIndexed(captureWorkType);
        EnsureWorkTypeIndexed(haulingWorkType);
        EnsureWorkTypeIndexed(doctorWorkType);

        var settings = new CaptureSettingsService
        {
            AllowHaulingMechanoids = true,
            AllowMedicalMechanoids = false
        };

        var dualMechDef = CreateMechanoidDef("Mech_Dual", haulingWorkType, doctorWorkType);
        var pawn = CreateInitializedColonyMech(dualMechDef);
        var priorities = new Dictionary<WorkTypeDef, int> { [captureWorkType] = 0 };
        var notifyCount = 0;

        var service = new MechanoidCaptureService(
            settings,
            () => true,
            () => captureWorkType,
            () => haulingWorkType,
            () => doctorWorkType,
            () => [dualMechDef],
            () => [pawn],
            p => p == pawn,
            _ => notifyCount++,
            (p, wt) => p.def.race.mechEnabledWorkTypes?.Contains(wt) != true,
            (_, wt) => priorities.GetValueOrDefault(wt, 0),
            (_, wt, prio) => priorities[wt] = prio,
            (_, wt) => priorities[wt] = 0);

        // Enable hauling -> adds CaptureThemCapture to def and sets default priority on pawn
        service.ApplySettings();
        Assert.AreEqual(1, notifyCount);
        Assert.AreEqual(Pawn_WorkSettings.DefaultPriority, priorities[captureWorkType]);

        // Re-applying with both enabled must not alter priority or duplicate
        settings.AllowMedicalMechanoids = true;
        priorities[captureWorkType] = 1;
        service.ApplySettings();
        Assert.AreEqual(2, notifyCount);
        Assert.AreEqual(1, priorities[captureWorkType]);
        Assert.AreEqual(1, dualMechDef.race.mechEnabledWorkTypes.Count(w => w == captureWorkType));

        // Disabling both -> removes from def and disables on pawn
        settings.AllowHaulingMechanoids = false;
        settings.AllowMedicalMechanoids = false;
        service.ApplySettings();
        Assert.AreEqual(3, notifyCount);
        Assert.AreEqual(0, priorities[captureWorkType]);
        Assert.AreEqual(0, dualMechDef.race.mechEnabledWorkTypes.Count(w => w == captureWorkType));
    }

    private MechanoidCaptureService CreateService(
        ICaptureSettingsService settings,
        bool biotechActive,
        IEnumerable<ThingDef>? allDefs = null,
        IEnumerable<Pawn>? playerPawns = null,
        Func<Pawn, bool>? isColonyMech = null)
    {
        return new MechanoidCaptureService(
            settings,
            () => biotechActive,
            () => captureWorkType,
            () => haulingWorkType,
            () => doctorWorkType,
            () => allDefs ?? Array.Empty<ThingDef>(),
            () => playerPawns ?? Array.Empty<Pawn>(),
            isColonyMech);
    }

    private static ThingDef CreateMechanoidDef(string defName, params WorkTypeDef[] enabledWorkTypes)
    {
        var race = new RaceProperties
        {
            mechEnabledWorkTypes = new List<WorkTypeDef>(enabledWorkTypes)
        };
        typeof(RaceProperties).GetField("fleshType", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
            ?.SetValue(race, FleshTypeDefOf.Mechanoid);
        typeof(RaceProperties).GetField("intelligence", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
            ?.SetValue(race, Intelligence.ToolUser);

        return new ThingDef
        {
            defName = defName,
            race = race
        };
    }

    private static ThingDef CreateHumanlikeDef(string defName)
    {
        var race = new RaceProperties();
        typeof(RaceProperties).GetField("intelligence", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
            ?.SetValue(race, Intelligence.Humanlike);

        return new ThingDef
        {
            defName = defName,
            race = race
        };
    }

    private static void EnsureWorkTypeIndexed(WorkTypeDef workType)
    {
        if (!DefDatabase<WorkTypeDef>.AllDefsListForReading.Contains(workType))
        {
            DefDatabase<WorkTypeDef>.Add(workType);
        }
    }

    private static Pawn CreateInitializedColonyMech(ThingDef def)
    {
        var pawn = new Pawn
        {
            def = def
        };
        var workSettings = new Pawn_WorkSettings(pawn);
        var priorities = new DefMap<WorkTypeDef, int>();
        typeof(Pawn_WorkSettings)
            .GetField("priorities", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)
            ?.SetValue(workSettings, priorities);
        pawn.workSettings = workSettings;
        return pawn;
    }
}
