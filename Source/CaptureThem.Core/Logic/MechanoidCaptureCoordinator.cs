using System;
using System.Collections.Generic;
using CaptureThem.Core.Interfaces;

namespace CaptureThem.Core.Logic;

/// <summary>
/// Pure-logic coordinator for enabling, deduplicating, and synchronizing Biotech mechanoid Capture work.
/// Depends on segregated <see cref="IMechanoidDefCatalog{TDef, TWorkType}"/> and
/// <see cref="IMechanoidPawnWorkAdapter{TDef, TWorkType, TPawn}"/> abstractions so all domain rules execute
/// without RimWorld runtime dependencies.
/// </summary>
/// <typeparam name="TDef">The mechanoid definition type (e.g., RimWorld <c>ThingDef</c>).</typeparam>
/// <typeparam name="TWorkType">The work type definition type (e.g., RimWorld <c>WorkTypeDef</c>).</typeparam>
/// <typeparam name="TPawn">The pawn type (e.g., RimWorld <c>Pawn</c>).</typeparam>
public sealed class MechanoidCaptureCoordinator<TDef, TWorkType, TPawn>
    where TDef : class
    where TWorkType : class
    where TPawn : class
{
    private readonly Func<ICaptureSettingsService> settingsAccessor;
    private readonly IMechanoidDefCatalog<TDef, TWorkType> defCatalog;
    private readonly IMechanoidPawnWorkAdapter<TDef, TWorkType, TPawn> pawnWorkAdapter;
    private readonly HashSet<TDef> managedMechanoidDefs = new();
    private readonly EqualityComparer<TWorkType> workTypeComparer = EqualityComparer<TWorkType>.Default;

    /// <summary>
    /// Initializes a new instance of the <see cref="MechanoidCaptureCoordinator{TDef, TWorkType, TPawn}"/> class.
    /// </summary>
    /// <param name="settingsAccessor">Delegate providing the active <see cref="ICaptureSettingsService"/>.</param>
    /// <param name="defCatalog">Adapter providing Biotech activation state and mechanoid definitions.</param>
    /// <param name="pawnWorkAdapter">Adapter providing colony mechanoid pawn queries and work priority mutations.</param>
    /// <exception cref="ArgumentNullException">Thrown when any required dependency is <c>null</c>.</exception>
    public MechanoidCaptureCoordinator(
        Func<ICaptureSettingsService> settingsAccessor,
        IMechanoidDefCatalog<TDef, TWorkType> defCatalog,
        IMechanoidPawnWorkAdapter<TDef, TWorkType, TPawn> pawnWorkAdapter)
    {
        this.settingsAccessor = settingsAccessor ?? throw new ArgumentNullException(nameof(settingsAccessor));
        this.defCatalog = defCatalog ?? throw new ArgumentNullException(nameof(defCatalog));
        this.pawnWorkAdapter = pawnWorkAdapter ?? throw new ArgumentNullException(nameof(pawnWorkAdapter));
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="MechanoidCaptureCoordinator{TDef, TWorkType, TPawn}"/> class
    /// with a fixed settings instance.
    /// </summary>
    /// <param name="settingsService">The settings service instance.</param>
    /// <param name="defCatalog">Adapter providing Biotech activation state and mechanoid definitions.</param>
    /// <param name="pawnWorkAdapter">Adapter providing colony mechanoid pawn queries and work priority mutations.</param>
    /// <exception cref="ArgumentNullException">Thrown when any required dependency is <c>null</c>.</exception>
    public MechanoidCaptureCoordinator(
        ICaptureSettingsService settingsService,
        IMechanoidDefCatalog<TDef, TWorkType> defCatalog,
        IMechanoidPawnWorkAdapter<TDef, TWorkType, TPawn> pawnWorkAdapter)
        : this(
            settingsService != null ? () => settingsService : throw new ArgumentNullException(nameof(settingsService)),
            defCatalog,
            pawnWorkAdapter)
    {
    }

    /// <summary>
    /// Gets a value indicating whether Biotech is currently active.
    /// </summary>
    public bool IsBiotechActive => defCatalog.IsBiotechActive;

    /// <summary>
    /// Determines whether the specified definition represents a mechanoid capable of hauling.
    /// </summary>
    /// <param name="def">The definition to inspect.</param>
    /// <returns><c>true</c> if the definition is a mechanoid with hauling work enabled; otherwise, <c>false</c>.</returns>
    public bool IsHaulingMechanoid(TDef? def)
    {
        return HasMechanoidWorkType(def, defCatalog.HaulingWorkType);
    }

    /// <summary>
    /// Determines whether the specified definition represents a mechanoid capable of medical work.
    /// </summary>
    /// <param name="def">The definition to inspect.</param>
    /// <returns><c>true</c> if the definition is a mechanoid with medical work enabled; otherwise, <c>false</c>.</returns>
    public bool IsMedicalMechanoid(TDef? def)
    {
        return HasMechanoidWorkType(def, defCatalog.DoctorWorkType);
    }

    /// <summary>
    /// Determines whether Capture work should be enabled for the specified mechanoid definition under current settings.
    /// </summary>
    /// <param name="def">The definition to evaluate.</param>
    /// <returns><c>true</c> if Capture work should be enabled; otherwise, <c>false</c>.</returns>
    public bool ShouldEnableCaptureForMechanoid(TDef? def)
    {
        if (!IsBiotechActive || def == null || !defCatalog.IsMechanoidDef(def))
        {
            return false;
        }

        var enabledWorkTypes = defCatalog.GetEnabledWorkTypes(def);
        if (enabledWorkTypes == null)
        {
            return false;
        }

        var settings = settingsAccessor();
        return ShouldEnableCaptureForWorkTypes(
            enabledWorkTypes,
            settings.AllowHaulingMechanoids,
            settings.AllowMedicalMechanoids,
            defCatalog.HaulingWorkType,
            defCatalog.DoctorWorkType);
    }

    /// <summary>
    /// Applies current mechanoid capture settings to all loaded definitions and synchronizes active colony mechanoids.
    /// Guarantees single Capture work entries for dual-capable mechanoids and preserves externally configured Capture work.
    /// </summary>
    /// <remarks>
    /// Resolves settings and work type references once per pass to avoid redundant lookups across all definitions.
    /// <b>Time Complexity:</b> O(D * W + P) where D is definition count, W is average work types per mechanoid, and P is active player pawns.
    /// <b>Space Complexity:</b> O(M) where M is the number of mechanoid definitions managed by this coordinator.
    /// </remarks>
    public void ApplySettings()
    {
        if (!IsBiotechActive)
        {
            return;
        }

        var captureWorkType = defCatalog.CaptureWorkType;
        if (captureWorkType == null)
        {
            return;
        }

        var settings = settingsAccessor();
        var allowHauling = settings.AllowHaulingMechanoids;
        var allowMedical = settings.AllowMedicalMechanoids;
        var haulingWorkType = allowHauling ? defCatalog.HaulingWorkType : null;
        var doctorWorkType = allowMedical ? defCatalog.DoctorWorkType : null;

        foreach (var def in defCatalog.GetAllDefs())
        {
            ApplyToDef(def, captureWorkType, allowHauling, allowMedical, haulingWorkType, doctorWorkType);
        }

        foreach (var pawn in pawnWorkAdapter.GetPlayerPawns())
        {
            SyncPawnWorkSettings(pawn, captureWorkType, allowHauling, allowMedical, haulingWorkType, doctorWorkType);
        }
    }

    /// <summary>
    /// Synchronizes an individual pawn's work settings with the current mechanoid capture configuration.
    /// </summary>
    /// <param name="pawn">The pawn to synchronize, or <c>null</c>.</param>
    public void SyncPawnWorkSettings(TPawn? pawn)
    {
        if (!IsBiotechActive || pawn == null)
        {
            return;
        }

        var captureWorkType = defCatalog.CaptureWorkType;
        if (captureWorkType == null)
        {
            return;
        }

        var settings = settingsAccessor();
        var allowHauling = settings.AllowHaulingMechanoids;
        var allowMedical = settings.AllowMedicalMechanoids;
        var haulingWorkType = allowHauling ? defCatalog.HaulingWorkType : null;
        var doctorWorkType = allowMedical ? defCatalog.DoctorWorkType : null;

        SyncPawnWorkSettings(pawn, captureWorkType, allowHauling, allowMedical, haulingWorkType, doctorWorkType);
    }

    private void SyncPawnWorkSettings(
        TPawn? pawn,
        TWorkType captureWorkType,
        bool allowHauling,
        bool allowMedical,
        TWorkType? haulingWorkType,
        TWorkType? doctorWorkType)
    {
        if (pawn == null ||
            !pawnWorkAdapter.IsColonyMech(pawn) ||
            !pawnWorkAdapter.IsWorkSettingsInitialized(pawn))
        {
            return;
        }

        pawnWorkAdapter.NotifyDisabledWorkTypesChanged(pawn);

        var pawnDef = pawnWorkAdapter.GetPawnDef(pawn);
        var enabledWorkTypes = pawnDef != null && defCatalog.IsMechanoidDef(pawnDef)
            ? defCatalog.GetEnabledWorkTypes(pawnDef)
            : null;

        var shouldEnable = enabledWorkTypes != null &&
                           ShouldEnableCaptureForWorkTypes(
                               enabledWorkTypes,
                               allowHauling,
                               allowMedical,
                               haulingWorkType,
                               doctorWorkType);

        if (shouldEnable)
        {
            if (!pawnWorkAdapter.IsWorkTypeDisabled(pawn, captureWorkType) &&
                pawnWorkAdapter.GetWorkPriority(pawn, captureWorkType) == 0)
            {
                pawnWorkAdapter.SetWorkPriority(pawn, captureWorkType, pawnWorkAdapter.DefaultWorkPriority);
            }
        }
        else if (pawnWorkAdapter.GetWorkPriority(pawn, captureWorkType) > 0 &&
                 pawnWorkAdapter.IsWorkTypeDisabled(pawn, captureWorkType))
        {
            pawnWorkAdapter.DisableWorkType(pawn, captureWorkType);
        }
    }

    private void ApplyToDef(
        TDef? def,
        TWorkType captureWorkType,
        bool allowHauling,
        bool allowMedical,
        TWorkType? haulingWorkType,
        TWorkType? doctorWorkType)
    {
        if (def == null || !defCatalog.IsMechanoidDef(def))
        {
            return;
        }

        var enabledWorkTypes = defCatalog.GetEnabledWorkTypes(def);
        if (enabledWorkTypes == null)
        {
            return;
        }

        if (ShouldEnableCaptureForWorkTypes(enabledWorkTypes, allowHauling, allowMedical, haulingWorkType, doctorWorkType))
        {
            EnsureSingleWorkTypeEntry(enabledWorkTypes, captureWorkType, def);
        }
        else if (managedMechanoidDefs.Remove(def))
        {
            RemoveAllMatchingWorkTypes(enabledWorkTypes, captureWorkType);
        }
    }

    private bool ShouldEnableCaptureForWorkTypes(
        IList<TWorkType> enabledWorkTypes,
        bool allowHauling,
        bool allowMedical,
        TWorkType? haulingWorkType,
        TWorkType? doctorWorkType)
    {
        return (allowHauling && ContainsWorkType(enabledWorkTypes, haulingWorkType)) ||
               (allowMedical && ContainsWorkType(enabledWorkTypes, doctorWorkType));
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
        if (targetWorkType == null || def == null || !defCatalog.IsMechanoidDef(def))
        {
            return false;
        }

        var enabledWorkTypes = defCatalog.GetEnabledWorkTypes(def);
        return enabledWorkTypes != null && ContainsWorkType(enabledWorkTypes, targetWorkType);
    }

    private bool ContainsWorkType(IList<TWorkType> enabledWorkTypes, TWorkType? targetWorkType)
    {
        if (targetWorkType == null)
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
