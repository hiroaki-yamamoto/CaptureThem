using System;
using System.Collections.Generic;
using CaptureThem.Core.Interfaces;
using CaptureThem.Core.Logic;
using CaptureThem.Interfaces;
using RimWorld;
using Verse;
using ICoreCaptureSettingsService = CaptureThem.Core.Interfaces.ICaptureSettingsService;
using IModCaptureSettingsService = CaptureThem.Interfaces.ICaptureSettingsService;

namespace CaptureThem.Services;

/// <summary>
/// RimWorld adapter implementing <see cref="IMechanoidCaptureService"/>.
/// Bridges RimWorld Biotech definitions and colony mechanoids to <see cref="MechanoidCaptureCoordinator{TDef, TWorkType, TPawn}"/>
/// through segregated <see cref="IMechanoidDefCatalog{TDef, TWorkType}"/> and
/// <see cref="IMechanoidPawnWorkAdapter{TDef, TWorkType, TPawn}"/> adapters.
/// </summary>
public class MechanoidCaptureService : IMechanoidCaptureService
{
    private const string CaptureWorkTypeDefName = "CaptureThemCapture";

    private readonly MechanoidCaptureCoordinator<ThingDef, WorkTypeDef, Pawn> coordinator;

    /// <summary>
    /// Initializes a new instance of the <see cref="MechanoidCaptureService"/> class.
    /// </summary>
    /// <param name="settingsService">Optional settings service override.</param>
    /// <param name="defCatalog">Optional Biotech definition catalog adapter override.</param>
    /// <param name="pawnWorkAdapter">Optional colony mechanoid pawn work adapter override.</param>
    public MechanoidCaptureService(
        IModCaptureSettingsService? settingsService = null,
        IMechanoidDefCatalog<ThingDef, WorkTypeDef>? defCatalog = null,
        IMechanoidPawnWorkAdapter<ThingDef, WorkTypeDef, Pawn>? pawnWorkAdapter = null)
    {
        Func<ICoreCaptureSettingsService> settingsAccessor = settingsService != null
            ? () => settingsService
            : static () => CaptureThemServices.SettingsService;

        coordinator = new MechanoidCaptureCoordinator<ThingDef, WorkTypeDef, Pawn>(
            settingsAccessor,
            defCatalog ?? new RimWorldMechanoidDefCatalog(),
            pawnWorkAdapter ?? new RimWorldMechanoidPawnWorkAdapter());
    }

    /// <inheritdoc />
    public bool IsBiotechActive => coordinator.IsBiotechActive;

    /// <inheritdoc />
    public bool IsHaulingMechanoid(ThingDef? thingDef)
    {
        return coordinator.IsHaulingMechanoid(thingDef);
    }

    /// <inheritdoc />
    public bool IsMedicalMechanoid(ThingDef? thingDef)
    {
        return coordinator.IsMedicalMechanoid(thingDef);
    }

    /// <inheritdoc />
    public bool ShouldEnableCaptureForMechanoid(ThingDef? thingDef)
    {
        return coordinator.ShouldEnableCaptureForMechanoid(thingDef);
    }

    /// <inheritdoc />
    public void ApplySettings()
    {
        coordinator.ApplySettings();
    }

    /// <inheritdoc />
    public void SyncPawnWorkSettings(Pawn? pawn)
    {
        coordinator.SyncPawnWorkSettings(pawn);
    }

    private sealed class RimWorldMechanoidDefCatalog : IMechanoidDefCatalog<ThingDef, WorkTypeDef>
    {
        public bool IsBiotechActive
        {
            get
            {
                try
                {
                    return ModsConfig.BiotechActive;
                }
                catch
                {
                    return false;
                }
            }
        }

        public WorkTypeDef? CaptureWorkType
        {
            get
            {
                try
                {
                    return DefDatabase<WorkTypeDef>.GetNamedSilentFail(CaptureWorkTypeDefName);
                }
                catch
                {
                    return null;
                }
            }
        }

        public WorkTypeDef? HaulingWorkType => WorkTypeDefOf.Hauling;

        public WorkTypeDef? DoctorWorkType => WorkTypeDefOf.Doctor;

        public IEnumerable<ThingDef> GetAllDefs()
        {
            try
            {
                return DefDatabase<ThingDef>.AllDefsListForReading;
            }
            catch
            {
                return Array.Empty<ThingDef>();
            }
        }

        public bool IsMechanoidDef(ThingDef def)
        {
            return def.race is { IsMechanoid: true };
        }

        public IList<WorkTypeDef>? GetEnabledWorkTypes(ThingDef def)
        {
            return def.race?.mechEnabledWorkTypes;
        }
    }

    private sealed class RimWorldMechanoidPawnWorkAdapter : IMechanoidPawnWorkAdapter<ThingDef, WorkTypeDef, Pawn>
    {
        public int DefaultWorkPriority => Pawn_WorkSettings.DefaultPriority;

        public IEnumerable<Pawn> GetPlayerPawns()
        {
            try
            {
                if (Current.ProgramState != ProgramState.Playing)
                {
                    return Array.Empty<Pawn>();
                }

                return (IEnumerable<Pawn>?)PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_OfPlayerFaction
                    ?? Array.Empty<Pawn>();
            }
            catch
            {
                return Array.Empty<Pawn>();
            }
        }

        public bool IsColonyMech(Pawn pawn)
        {
            try
            {
                return pawn.IsColonyMech;
            }
            catch
            {
                return false;
            }
        }

        public bool IsWorkSettingsInitialized(Pawn pawn)
        {
            return pawn.workSettings is { Initialized: true };
        }

        public ThingDef? GetPawnDef(Pawn pawn)
        {
            return pawn.def;
        }

        public void NotifyDisabledWorkTypesChanged(Pawn pawn)
        {
            pawn.Notify_DisabledWorkTypesChanged();
        }

        public bool IsWorkTypeDisabled(Pawn pawn, WorkTypeDef workType)
        {
            return pawn.WorkTypeIsDisabled(workType);
        }

        public int GetWorkPriority(Pawn pawn, WorkTypeDef workType)
        {
            return pawn.workSettings.GetPriority(workType);
        }

        public void SetWorkPriority(Pawn pawn, WorkTypeDef workType, int priority)
        {
            pawn.workSettings.SetPriority(workType, priority);
        }

        public void DisableWorkType(Pawn pawn, WorkTypeDef workType)
        {
            pawn.workSettings.Disable(workType);
        }
    }
}
