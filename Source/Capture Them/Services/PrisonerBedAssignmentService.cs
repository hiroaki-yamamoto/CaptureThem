using System;
using CaptureThem.Core.Interfaces;
using CaptureThem.Core.Logic;
using CaptureThem.Interfaces;
using RimWorld;
using Verse;
using Verse.AI;

namespace CaptureThem.Services;

/// <summary>
/// RimWorld adapter implementing <see cref="IPrisonerBedAssignmentService"/>.
/// Delegates negative caching, throttling, and fallback search coordination to <see cref="IPrisonerBedCache"/>
/// while executing bed lookups and reservations via RimWorld's <see cref="RestUtility"/>.
/// </summary>
public class PrisonerBedAssignmentService : IPrisonerBedAssignmentService
{
    /// <summary>
    /// Default duration in game ticks to throttle subsequent bed searches on a map where no prisoner beds were found.
    /// </summary>
    public const int DefaultThrottleTicks = PrisonerBedCache.DefaultThrottleTicks;

    private readonly IPrisonerBedCache bedCache;

    /// <summary>
    /// Initializes a new instance of the <see cref="PrisonerBedAssignmentService"/> class.
    /// </summary>
    /// <param name="tickProvider">Optional tick provider function for retrieving current game ticks. Defaults to <see cref="Find.TickManager"/>.</param>
    /// <param name="throttleTicks">Duration in ticks before throttled searches expire.</param>
    public PrisonerBedAssignmentService(Func<int>? tickProvider = null, int throttleTicks = DefaultThrottleTicks)
        : this(new PrisonerBedCache(tickProvider ?? GetCurrentTicks, throttleTicks))
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="PrisonerBedAssignmentService"/> class with an explicit cache implementation.
    /// </summary>
    /// <param name="bedCache">The prisoner bed cache instance.</param>
    public PrisonerBedAssignmentService(IPrisonerBedCache bedCache)
    {
        this.bedCache = bedCache ?? throw new ArgumentNullException(nameof(bedCache));
    }

    /// <inheritdoc />
    public Building_Bed? FindBedFor(Pawn victim, Pawn capturer, bool allowFallback = true)
    {
        if (victim == null || capturer == null)
        {
            return null;
        }

        var targetMap = victim.Map ?? capturer.Map;
        return bedCache.FindBedWithFallback(
            targetMap?.uniqueID,
            allowFallback,
            useFallback => RestUtility.FindBedFor(victim, capturer, false, useFallback, GuestStatus.Prisoner));
    }

    /// <inheritdoc />
    public bool CanReserveBed(Pawn capturer, Building_Bed bed, bool forced)
    {
        if (capturer == null || bed == null)
        {
            return false;
        }

        return capturer.CanReserve(bed, 1, -1, null, forced);
    }

    /// <inheritdoc />
    public bool HasKnownAvailableBed(Map? map)
    {
        return bedCache.HasKnownAvailableBed(map?.uniqueID);
    }

    /// <inheritdoc />
    public void InvalidateBedCache(Map? map = null)
    {
        bedCache.Invalidate(map?.uniqueID);
    }

    /// <summary>
    /// Explicitly registers that no beds were found on the specified map, initiating the throttle timer.
    /// </summary>
    /// <param name="map">The map where no prisoner beds were found.</param>
    internal void RegisterNoBedFound(Map map)
    {
        if (map == null)
        {
            return;
        }

        bedCache.RegisterNoBedFound(map.uniqueID);
    }

    private static int GetCurrentTicks()
    {
        try
        {
            return Current.ProgramState == ProgramState.Playing ? Find.TickManager.TicksGame : 0;
        }
        catch
        {
            return 0;
        }
    }
}
