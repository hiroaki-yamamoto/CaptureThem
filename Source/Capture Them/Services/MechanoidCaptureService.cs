using System;
using System.Collections.Generic;
using CaptureThem.Core.Logic;
using CaptureThem.Interfaces;
using RimWorld;
using Verse;

namespace CaptureThem.Services;

/// <summary>
/// RimWorld adapter implementing <see cref="IMechanoidCaptureService"/>.
/// Bridges RimWorld Biotech defs and colony mechanoids to the pure <see cref="MechanoidCaptureCoordinator{TDef, TWorkType, TPawn}"/>.
/// </summary>
public class MechanoidCaptureService : IMechanoidCaptureService
{
    private const string CaptureWorkTypeDefName = "CaptureThemCapture";

    private readonly MechanoidCaptureCoordinator<ThingDef, WorkTypeDef, Pawn> coordinator;

    /// <summary>
    /// Initializes a new instance of the <see cref="MechanoidCaptureService"/> class.
    /// </summary>
    /// <param name="settingsService">Optional settings service override.</param>
    /// <param name="isBiotechActiveProvider">Optional Biotech active state provider.</param>
    /// <param name="captureWorkTypeProvider">Optional Capture WorkTypeDef provider.</param>
    /// <param name="haulingWorkTypeProvider">Optional Hauling WorkTypeDef provider.</param>
    /// <param name="doctorWorkTypeProvider">Optional Doctor WorkTypeDef provider.</param>
    /// <param name="allThingDefsProvider">Optional provider for all loaded ThingDefs.</param>
    /// <param name="playerPawnsProvider">Optional provider for active player-faction pawns.</param>
    /// <param name="isColonyMechPredicate">Optional predicate evaluating whether a pawn is a colony mechanoid.</param>
    /// <param name="notifyDisabledWorkTypesAction">Optional callback for notifying a pawn that disabled work types changed.</param>
    /// <param name="isWorkTypeDisabledPredicate">Optional predicate evaluating whether a work type is disabled for a pawn.</param>
    /// <param name="getWorkPriorityFunc">Optional function reading a pawn's current priority for a work type.</param>
    /// <param name="setWorkPriorityAction">Optional callback setting a pawn's priority for a work type.</param>
    /// <param name="disableWorkTypeAction">Optional callback disabling a work type on a pawn.</param>
    public MechanoidCaptureService(
        ICaptureSettingsService? settingsService = null,
        Func<bool>? isBiotechActiveProvider = null,
        Func<WorkTypeDef?>? captureWorkTypeProvider = null,
        Func<WorkTypeDef?>? haulingWorkTypeProvider = null,
        Func<WorkTypeDef?>? doctorWorkTypeProvider = null,
        Func<IEnumerable<ThingDef>>? allThingDefsProvider = null,
        Func<IEnumerable<Pawn>>? playerPawnsProvider = null,
        Func<Pawn, bool>? isColonyMechPredicate = null,
        Action<Pawn>? notifyDisabledWorkTypesAction = null,
        Func<Pawn, WorkTypeDef, bool>? isWorkTypeDisabledPredicate = null,
        Func<Pawn, WorkTypeDef, int>? getWorkPriorityFunc = null,
        Action<Pawn, WorkTypeDef, int>? setWorkPriorityAction = null,
        Action<Pawn, WorkTypeDef>? disableWorkTypeAction = null)
    {
        Func<Core.Interfaces.ICaptureSettingsService> settingsAccessor = settingsService != null
            ? () => settingsService
            : () => CaptureThemServices.SettingsService;

        coordinator = new MechanoidCaptureCoordinator<ThingDef, WorkTypeDef, Pawn>(
            settingsAccessor: settingsAccessor,
            isBiotechActiveProvider: isBiotechActiveProvider ?? DefaultIsBiotechActive,
            captureWorkTypeProvider: captureWorkTypeProvider ?? DefaultGetCaptureWorkType,
            haulingWorkTypeProvider: haulingWorkTypeProvider ?? (() => WorkTypeDefOf.Hauling),
            doctorWorkTypeProvider: doctorWorkTypeProvider ?? (() => WorkTypeDefOf.Doctor),
            allDefsProvider: allThingDefsProvider ?? DefaultGetAllThingDefs,
            isMechanoidDefPredicate: static def => def.race is { IsMechanoid: true },
            getEnabledWorkTypesFunc: static def => def.race?.mechEnabledWorkTypes,
            playerPawnsProvider: playerPawnsProvider ?? DefaultGetPlayerPawns,
            isColonyMechPredicate: isColonyMechPredicate ?? DefaultIsColonyMech,
            isWorkSettingsInitializedPredicate: static pawn => pawn.workSettings is { Initialized: true },
            getPawnDefFunc: static pawn => pawn.def,
            notifyDisabledWorkTypesAction: notifyDisabledWorkTypesAction ?? (static p => p.Notify_DisabledWorkTypesChanged()),
            isWorkTypeDisabledPredicate: isWorkTypeDisabledPredicate ?? (static (p, wt) => p.WorkTypeIsDisabled(wt)),
            getWorkPriorityFunc: getWorkPriorityFunc ?? (static (p, wt) => p.workSettings.GetPriority(wt)),
            setWorkPriorityAction: setWorkPriorityAction ?? (static (p, wt, prio) => p.workSettings.SetPriority(wt, prio)),
            disableWorkTypeAction: disableWorkTypeAction ?? (static (p, wt) => p.workSettings.Disable(wt)),
            defaultWorkPriority: Pawn_WorkSettings.DefaultPriority);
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

    private static bool DefaultIsBiotechActive()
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

    private static WorkTypeDef? DefaultGetCaptureWorkType()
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

    private static IEnumerable<ThingDef> DefaultGetAllThingDefs()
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

    private static IEnumerable<Pawn> DefaultGetPlayerPawns()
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

    private static bool DefaultIsColonyMech(Pawn pawn)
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
}
