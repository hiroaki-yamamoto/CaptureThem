using System;
using System.Collections.Generic;
using CaptureThem.Interfaces;
using Verse;

namespace CaptureThem.Services;

/// <summary>
/// Provides default implementation for managing capture designations on pawns and other things.
/// Encapsulates direct interaction with RimWorld's <see cref="DesignationManager"/>.
/// </summary>
public class CaptureDesignationService : ICaptureDesignationService
{
    /// <inheritdoc />
    public DesignationDef DesignationDef => CaptureThemDefOf.CaptureThemCapture;

    /// <inheritdoc />
    public bool HasDesignation(Thing thing, Map? map = null)
    {
        if (thing == null)
        {
            return false;
        }

        var targetMap = ResolveMap(thing, map);
        return targetMap?.designationManager?.DesignationOn(thing, DesignationDef) != null;
    }

    /// <inheritdoc />
    public void Designate(Thing thing, Map map)
    {
        ArgumentNullException.ThrowIfNull(thing);
        ArgumentNullException.ThrowIfNull(map);

        if (map.designationManager == null)
        {
            return;
        }

        map.designationManager.RemoveAllDesignationsOn(thing);
        map.designationManager.AddDesignation(new Designation(thing, DesignationDef));
    }

    /// <inheritdoc />
    public void TryRemoveDesignation(Thing thing, Map? map = null)
    {
        if (thing == null)
        {
            return;
        }

        var targetMap = ResolveMap(thing, map);
        targetMap?.designationManager?.TryRemoveDesignationOn(thing, DesignationDef);
    }

    /// <inheritdoc />
    public bool AnySpawnedDesignation(Map map)
    {
        if (map?.designationManager == null)
        {
            return false;
        }

        return map.designationManager.AnySpawnedDesignationOfDef(DesignationDef);
    }

    /// <inheritdoc />
    public IEnumerable<Thing> GetDesignatedThings(Map map)
    {
        if (map?.designationManager == null)
        {
            yield break;
        }

        foreach (var designation in map.designationManager.SpawnedDesignationsOfDef(DesignationDef))
        {
            if (designation.target.Thing is { } thing)
            {
                yield return thing;
            }
        }
    }

    private static Map? ResolveMap(Thing thing, Map? map)
    {
        return map ?? thing.Map ?? thing.MapHeld;
    }
}
