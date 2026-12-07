using System;
using System.Collections.Generic;
using CaptureThem.Interfaces;
using RimWorld;
using Verse;

namespace CaptureThem.Services;

/// <summary>
/// Default implementation of <see cref="IMechanoidCaptureService"/>.
/// Dynamically enables or disables <c>CaptureThemCapture</c> work on Biotech hauling and medical mechanoids
/// without duplicating work definitions on dual-capable mechanoids.
/// </summary>
public class MechanoidCaptureService : IMechanoidCaptureService
{
    private const string CaptureWorkTypeDefName = "CaptureThemCapture";

    private readonly Func<ICaptureSettingsService> settingsServiceAccessor;
    private readonly Func<bool> isBiotechActiveProvider;
    private readonly Func<WorkTypeDef?> captureWorkTypeProvider;
    private readonly Func<WorkTypeDef?> haulingWorkTypeProvider;
    private readonly Func<WorkTypeDef?> doctorWorkTypeProvider;
    private readonly Func<IEnumerable<ThingDef>> allThingDefsProvider;
    private readonly Func<IEnumerable<Pawn>> playerPawnsProvider;
    private readonly Func<Pawn, bool> isColonyMechPredicate;
    private readonly Action<Pawn> notifyDisabledWorkTypesAction;
    private readonly Func<Pawn, WorkTypeDef, bool> isWorkTypeDisabledPredicate;
    private readonly Func<Pawn, WorkTypeDef, int> getWorkPriorityFunc;
    private readonly Action<Pawn, WorkTypeDef, int> setWorkPriorityAction;
    private readonly Action<Pawn, WorkTypeDef> disableWorkTypeAction;
    private readonly HashSet<ThingDef> managedMechanoidDefs = new();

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
        settingsServiceAccessor = settingsService != null
            ? () => settingsService
            : () => CaptureThemServices.SettingsService;

        this.isBiotechActiveProvider = isBiotechActiveProvider ?? DefaultIsBiotechActive;
        this.captureWorkTypeProvider = captureWorkTypeProvider ?? DefaultGetCaptureWorkType;
        this.haulingWorkTypeProvider = haulingWorkTypeProvider ?? (() => WorkTypeDefOf.Hauling);
        this.doctorWorkTypeProvider = doctorWorkTypeProvider ?? (() => WorkTypeDefOf.Doctor);
        this.allThingDefsProvider = allThingDefsProvider ?? DefaultGetAllThingDefs;
        this.playerPawnsProvider = playerPawnsProvider ?? DefaultGetPlayerPawns;
        this.isColonyMechPredicate = isColonyMechPredicate ?? DefaultIsColonyMech;
        this.notifyDisabledWorkTypesAction = notifyDisabledWorkTypesAction ?? (p => p.Notify_DisabledWorkTypesChanged());
        this.isWorkTypeDisabledPredicate = isWorkTypeDisabledPredicate ?? ((p, wt) => p.WorkTypeIsDisabled(wt));
        this.getWorkPriorityFunc = getWorkPriorityFunc ?? ((p, wt) => p.workSettings.GetPriority(wt));
        this.setWorkPriorityAction = setWorkPriorityAction ?? ((p, wt, prio) => p.workSettings.SetPriority(wt, prio));
        this.disableWorkTypeAction = disableWorkTypeAction ?? ((p, wt) => p.workSettings.Disable(wt));
    }

    private ICaptureSettingsService SettingsService => settingsServiceAccessor();

    /// <inheritdoc />
    public bool IsBiotechActive => isBiotechActiveProvider();

    /// <inheritdoc />
    public bool IsHaulingMechanoid(ThingDef? thingDef)
    {
        return HasMechanoidWorkType(thingDef, haulingWorkTypeProvider());
    }

    /// <inheritdoc />
    public bool IsMedicalMechanoid(ThingDef? thingDef)
    {
        return HasMechanoidWorkType(thingDef, doctorWorkTypeProvider());
    }

    /// <inheritdoc />
    public bool ShouldEnableCaptureForMechanoid(ThingDef? thingDef)
    {
        if (!IsBiotechActive || thingDef?.race is not { IsMechanoid: true })
        {
            return false;
        }

        var settings = SettingsService;
        return (settings.AllowHaulingMechanoids && IsHaulingMechanoid(thingDef)) ||
               (settings.AllowMedicalMechanoids && IsMedicalMechanoid(thingDef));
    }

    /// <inheritdoc />
    public void ApplySettings()
    {
        if (!IsBiotechActive)
        {
            return;
        }

        var captureWorkType = captureWorkTypeProvider();
        if (captureWorkType == null)
        {
            return;
        }

        foreach (var thingDef in allThingDefsProvider())
        {
            ApplyToThingDef(thingDef, captureWorkType);
        }

        foreach (var pawn in playerPawnsProvider())
        {
            SyncPawnWorkSettings(pawn);
        }
    }

    /// <inheritdoc />
    public void SyncPawnWorkSettings(Pawn? pawn)
    {
        if (!IsBiotechActive || pawn == null || !isColonyMechPredicate(pawn))
        {
            return;
        }

        if (pawn.workSettings is not { Initialized: true })
        {
            return;
        }

        var captureWorkType = captureWorkTypeProvider();
        if (captureWorkType == null)
        {
            return;
        }

        notifyDisabledWorkTypesAction(pawn);

        if (ShouldEnableCaptureForMechanoid(pawn.def))
        {
            if (!isWorkTypeDisabledPredicate(pawn, captureWorkType) &&
                getWorkPriorityFunc(pawn, captureWorkType) == 0)
            {
                setWorkPriorityAction(pawn, captureWorkType, Pawn_WorkSettings.DefaultPriority);
            }
        }
        else if (getWorkPriorityFunc(pawn, captureWorkType) > 0 && isWorkTypeDisabledPredicate(pawn, captureWorkType))
        {
            disableWorkTypeAction(pawn, captureWorkType);
        }
    }

    private void ApplyToThingDef(ThingDef? thingDef, WorkTypeDef captureWorkType)
    {
        var enabledWorkTypes = thingDef?.race?.mechEnabledWorkTypes;
        if (thingDef == null || thingDef.race is not { IsMechanoid: true } || enabledWorkTypes == null)
        {
            return;
        }

        if (ShouldEnableCaptureForMechanoid(thingDef))
        {
            EnsureSingleWorkTypeEntry(enabledWorkTypes, captureWorkType, thingDef);
        }
        else if (managedMechanoidDefs.Remove(thingDef))
        {
            enabledWorkTypes.RemoveAll(workType => workType == captureWorkType);
        }
    }

    private void EnsureSingleWorkTypeEntry(List<WorkTypeDef> enabledWorkTypes, WorkTypeDef captureWorkType, ThingDef thingDef)
    {
        var firstIndex = enabledWorkTypes.IndexOf(captureWorkType);
        if (firstIndex < 0)
        {
            enabledWorkTypes.Add(captureWorkType);
            managedMechanoidDefs.Add(thingDef);
            return;
        }

        // Remove any accidental duplicates while preserving the first occurrence.
        for (var i = enabledWorkTypes.Count - 1; i > firstIndex; i--)
        {
            if (enabledWorkTypes[i] == captureWorkType)
            {
                enabledWorkTypes.RemoveAt(i);
            }
        }
    }

    private static bool HasMechanoidWorkType(ThingDef? thingDef, WorkTypeDef? targetWorkType)
    {
        if (targetWorkType == null || thingDef?.race is not { IsMechanoid: true })
        {
            return false;
        }

        var enabledWorkTypes = thingDef.race.mechEnabledWorkTypes;
        return enabledWorkTypes != null && enabledWorkTypes.Contains(targetWorkType);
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
