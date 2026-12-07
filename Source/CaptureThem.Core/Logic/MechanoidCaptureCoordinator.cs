using System;
using System.Collections.Generic;
using CaptureThem.Core.Interfaces;

namespace CaptureThem.Core.Logic;

/// <summary>
/// Pure-logic coordinator for enabling, deduplicating, and synchronizing Biotech mechanoid Capture work.
/// Parameterized over definition, work-type, and pawn types so all domain rules execute without RimWorld runtime dependencies.
/// </summary>
/// <typeparam name="TDef">The mechanoid definition type (e.g. RimWorld <c>ThingDef</c>).</typeparam>
/// <typeparam name="TWorkType">The work type definition type (e.g. RimWorld <c>WorkTypeDef</c>).</typeparam>
/// <typeparam name="TPawn">The pawn type (e.g. RimWorld <c>Pawn</c>).</typeparam>
public sealed class MechanoidCaptureCoordinator<TDef, TWorkType, TPawn>
    where TDef : class
    where TWorkType : class
    where TPawn : class
{
    private readonly Func<ICaptureSettingsService> settingsAccessor;
    private readonly Func<bool> isBiotechActiveProvider;
    private readonly Func<TWorkType?> captureWorkTypeProvider;
    private readonly Func<TWorkType?> haulingWorkTypeProvider;
    private readonly Func<TWorkType?> doctorWorkTypeProvider;
    private readonly Func<IEnumerable<TDef>> allDefsProvider;
    private readonly Func<TDef, bool> isMechanoidDefPredicate;
    private readonly Func<TDef, IList<TWorkType>?> getEnabledWorkTypesFunc;
    private readonly Func<IEnumerable<TPawn>> playerPawnsProvider;
    private readonly Func<TPawn, bool> isColonyMechPredicate;
    private readonly Func<TPawn, bool> isWorkSettingsInitializedPredicate;
    private readonly Func<TPawn, TDef?> getPawnDefFunc;
    private readonly Action<TPawn> notifyDisabledWorkTypesAction;
    private readonly Func<TPawn, TWorkType, bool> isWorkTypeDisabledPredicate;
    private readonly Func<TPawn, TWorkType, int> getWorkPriorityFunc;
    private readonly Action<TPawn, TWorkType, int> setWorkPriorityAction;
    private readonly Action<TPawn, TWorkType> disableWorkTypeAction;
    private readonly int defaultWorkPriority;
    private readonly HashSet<TDef> managedMechanoidDefs = new();
    private readonly EqualityComparer<TWorkType> workTypeComparer = EqualityComparer<TWorkType>.Default;

    /// <summary>
    /// Initializes a new instance of the <see cref="MechanoidCaptureCoordinator{TDef, TWorkType, TPawn}"/> class.
    /// </summary>
    /// <param name="settingsAccessor">Delegate providing the active <see cref="ICaptureSettingsService"/>.</param>
    /// <param name="isBiotechActiveProvider">Delegate indicating whether Biotech is active.</param>
    /// <param name="captureWorkTypeProvider">Delegate resolving the Capture work type definition.</param>
    /// <param name="haulingWorkTypeProvider">Delegate resolving the Hauling work type definition.</param>
    /// <param name="doctorWorkTypeProvider">Delegate resolving the Doctor/Medical work type definition.</param>
    /// <param name="allDefsProvider">Delegate enumerating all loaded definitions.</param>
    /// <param name="isMechanoidDefPredicate">Predicate identifying whether a definition represents a mechanoid.</param>
    /// <param name="getEnabledWorkTypesFunc">Delegate returning the mutable list of enabled work types for a mechanoid definition.</param>
    /// <param name="playerPawnsProvider">Delegate enumerating active player-faction pawns.</param>
    /// <param name="isColonyMechPredicate">Predicate identifying whether a pawn is a colony mechanoid.</param>
    /// <param name="isWorkSettingsInitializedPredicate">Predicate identifying whether a pawn's work settings are initialized.</param>
    /// <param name="getPawnDefFunc">Delegate returning a pawn's definition.</param>
    /// <param name="notifyDisabledWorkTypesAction">Callback notifying a pawn that disabled work types changed.</param>
    /// <param name="isWorkTypeDisabledPredicate">Predicate checking if a work type is disabled for a pawn.</param>
    /// <param name="getWorkPriorityFunc">Delegate reading a pawn's priority for a work type.</param>
    /// <param name="setWorkPriorityAction">Callback setting a pawn's priority for a work type.</param>
    /// <param name="disableWorkTypeAction">Callback disabling a work type on a pawn.</param>
    /// <param name="defaultWorkPriority">Default priority applied when enabling Capture work on a mechanoid pawn.</param>
    public MechanoidCaptureCoordinator(
        Func<ICaptureSettingsService> settingsAccessor,
        Func<bool> isBiotechActiveProvider,
        Func<TWorkType?> captureWorkTypeProvider,
        Func<TWorkType?> haulingWorkTypeProvider,
        Func<TWorkType?> doctorWorkTypeProvider,
        Func<IEnumerable<TDef>> allDefsProvider,
        Func<TDef, bool> isMechanoidDefPredicate,
        Func<TDef, IList<TWorkType>?> getEnabledWorkTypesFunc,
        Func<IEnumerable<TPawn>> playerPawnsProvider,
        Func<TPawn, bool> isColonyMechPredicate,
        Func<TPawn, bool> isWorkSettingsInitializedPredicate,
        Func<TPawn, TDef?> getPawnDefFunc,
        Action<TPawn> notifyDisabledWorkTypesAction,
        Func<TPawn, TWorkType, bool> isWorkTypeDisabledPredicate,
        Func<TPawn, TWorkType, int> getWorkPriorityFunc,
        Action<TPawn, TWorkType, int> setWorkPriorityAction,
        Action<TPawn, TWorkType> disableWorkTypeAction,
        int defaultWorkPriority = 3)
    {
        this.settingsAccessor = settingsAccessor ?? throw new ArgumentNullException(nameof(settingsAccessor));
        this.isBiotechActiveProvider = isBiotechActiveProvider ?? throw new ArgumentNullException(nameof(isBiotechActiveProvider));
        this.captureWorkTypeProvider = captureWorkTypeProvider ?? throw new ArgumentNullException(nameof(captureWorkTypeProvider));
        this.haulingWorkTypeProvider = haulingWorkTypeProvider ?? throw new ArgumentNullException(nameof(haulingWorkTypeProvider));
        this.doctorWorkTypeProvider = doctorWorkTypeProvider ?? throw new ArgumentNullException(nameof(doctorWorkTypeProvider));
        this.allDefsProvider = allDefsProvider ?? throw new ArgumentNullException(nameof(allDefsProvider));
        this.isMechanoidDefPredicate = isMechanoidDefPredicate ?? throw new ArgumentNullException(nameof(isMechanoidDefPredicate));
        this.getEnabledWorkTypesFunc = getEnabledWorkTypesFunc ?? throw new ArgumentNullException(nameof(getEnabledWorkTypesFunc));
        this.playerPawnsProvider = playerPawnsProvider ?? throw new ArgumentNullException(nameof(playerPawnsProvider));
        this.isColonyMechPredicate = isColonyMechPredicate ?? throw new ArgumentNullException(nameof(isColonyMechPredicate));
        this.isWorkSettingsInitializedPredicate = isWorkSettingsInitializedPredicate ?? throw new ArgumentNullException(nameof(isWorkSettingsInitializedPredicate));
        this.getPawnDefFunc = getPawnDefFunc ?? throw new ArgumentNullException(nameof(getPawnDefFunc));
        this.notifyDisabledWorkTypesAction = notifyDisabledWorkTypesAction ?? throw new ArgumentNullException(nameof(notifyDisabledWorkTypesAction));
        this.isWorkTypeDisabledPredicate = isWorkTypeDisabledPredicate ?? throw new ArgumentNullException(nameof(isWorkTypeDisabledPredicate));
        this.getWorkPriorityFunc = getWorkPriorityFunc ?? throw new ArgumentNullException(nameof(getWorkPriorityFunc));
        this.setWorkPriorityAction = setWorkPriorityAction ?? throw new ArgumentNullException(nameof(setWorkPriorityAction));
        this.disableWorkTypeAction = disableWorkTypeAction ?? throw new ArgumentNullException(nameof(disableWorkTypeAction));
        this.defaultWorkPriority = defaultWorkPriority;
    }

    /// <summary>
    /// Gets a value indicating whether Biotech is currently active.
    /// </summary>
    public bool IsBiotechActive => isBiotechActiveProvider();

    /// <summary>
    /// Determines whether the specified definition represents a mechanoid capable of hauling.
    /// </summary>
    /// <param name="def">The definition to inspect.</param>
    /// <returns><c>true</c> if the definition is a mechanoid with hauling work enabled; otherwise, <c>false</c>.</returns>
    public bool IsHaulingMechanoid(TDef? def)
    {
        return HasMechanoidWorkType(def, haulingWorkTypeProvider());
    }

    /// <summary>
    /// Determines whether the specified definition represents a mechanoid capable of medical work.
    /// </summary>
    /// <param name="def">The definition to inspect.</param>
    /// <returns><c>true</c> if the definition is a mechanoid with medical work enabled; otherwise, <c>false</c>.</returns>
    public bool IsMedicalMechanoid(TDef? def)
    {
        return HasMechanoidWorkType(def, doctorWorkTypeProvider());
    }

    /// <summary>
    /// Determines whether Capture work should be enabled for the specified mechanoid definition under current settings.
    /// </summary>
    /// <param name="def">The definition to evaluate.</param>
    /// <returns><c>true</c> if Capture work should be enabled; otherwise, <c>false</c>.</returns>
    public bool ShouldEnableCaptureForMechanoid(TDef? def)
    {
        if (!IsBiotechActive || def == null || !isMechanoidDefPredicate(def))
        {
            return false;
        }

        var settings = settingsAccessor();
        return (settings.AllowHaulingMechanoids && IsHaulingMechanoid(def)) ||
               (settings.AllowMedicalMechanoids && IsMedicalMechanoid(def));
    }

    /// <summary>
    /// Applies current mechanoid capture settings to all loaded definitions and synchronizes active colony mechanoids.
    /// Guarantees single Capture work entries for dual-capable mechanoids and preserves externally configured Capture work.
    /// </summary>
    /// <remarks>
    /// <b>Time Complexity:</b> O(D * W + P) where D is definition count, W is average work types per mechanoid, and P is active player pawns.
    /// <b>Space Complexity:</b> O(M) where M is the number of mechanoid definitions managed by this coordinator.
    /// </remarks>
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

        foreach (var def in allDefsProvider())
        {
            ApplyToDef(def, captureWorkType);
        }

        foreach (var pawn in playerPawnsProvider())
        {
            SyncPawnWorkSettings(pawn);
        }
    }

    /// <summary>
    /// Synchronizes an individual pawn's work settings with the current mechanoid capture configuration.
    /// </summary>
    /// <param name="pawn">The pawn to synchronize, or <c>null</c>.</param>
    public void SyncPawnWorkSettings(TPawn? pawn)
    {
        if (!IsBiotechActive || pawn == null || !isColonyMechPredicate(pawn))
        {
            return;
        }

        if (!isWorkSettingsInitializedPredicate(pawn))
        {
            return;
        }

        var captureWorkType = captureWorkTypeProvider();
        if (captureWorkType == null)
        {
            return;
        }

        notifyDisabledWorkTypesAction(pawn);

        if (ShouldEnableCaptureForMechanoid(getPawnDefFunc(pawn)))
        {
            if (!isWorkTypeDisabledPredicate(pawn, captureWorkType) &&
                getWorkPriorityFunc(pawn, captureWorkType) == 0)
            {
                setWorkPriorityAction(pawn, captureWorkType, defaultWorkPriority);
            }
        }
        else if (getWorkPriorityFunc(pawn, captureWorkType) > 0 && isWorkTypeDisabledPredicate(pawn, captureWorkType))
        {
            disableWorkTypeAction(pawn, captureWorkType);
        }
    }

    private void ApplyToDef(TDef? def, TWorkType captureWorkType)
    {
        if (def == null || !isMechanoidDefPredicate(def))
        {
            return;
        }

        var enabledWorkTypes = getEnabledWorkTypesFunc(def);
        if (enabledWorkTypes == null)
        {
            return;
        }

        if (ShouldEnableCaptureForMechanoid(def))
        {
            EnsureSingleWorkTypeEntry(enabledWorkTypes, captureWorkType, def);
        }
        else if (managedMechanoidDefs.Remove(def))
        {
            RemoveAllMatchingWorkTypes(enabledWorkTypes, captureWorkType);
        }
    }

    private void EnsureSingleWorkTypeEntry(IList<TWorkType> enabledWorkTypes, TWorkType captureWorkType, TDef def)
    {
        var firstIndex = -1;
        for (var i = 0; i < enabledWorkTypes.Count; i++)
        {
            if (workTypeComparer.Equals(enabledWorkTypes[i], captureWorkType))
            {
                firstIndex = i;
                break;
            }
        }

        if (firstIndex < 0)
        {
            enabledWorkTypes.Add(captureWorkType);
            managedMechanoidDefs.Add(def);
            return;
        }

        for (var i = enabledWorkTypes.Count - 1; i > firstIndex; i--)
        {
            if (workTypeComparer.Equals(enabledWorkTypes[i], captureWorkType))
            {
                enabledWorkTypes.RemoveAt(i);
            }
        }
    }

    private void RemoveAllMatchingWorkTypes(IList<TWorkType> enabledWorkTypes, TWorkType captureWorkType)
    {
        for (var i = enabledWorkTypes.Count - 1; i >= 0; i--)
        {
            if (workTypeComparer.Equals(enabledWorkTypes[i], captureWorkType))
            {
                enabledWorkTypes.RemoveAt(i);
            }
        }
    }

    private bool HasMechanoidWorkType(TDef? def, TWorkType? targetWorkType)
    {
        if (targetWorkType == null || def == null || !isMechanoidDefPredicate(def))
        {
            return false;
        }

        var enabledWorkTypes = getEnabledWorkTypesFunc(def);
        if (enabledWorkTypes == null)
        {
            return false;
        }

        for (var i = 0; i < enabledWorkTypes.Count; i++)
        {
            if (workTypeComparer.Equals(enabledWorkTypes[i], targetWorkType))
            {
                return true;
            }
        }

        return false;
    }
}
