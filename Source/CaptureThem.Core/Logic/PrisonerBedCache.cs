using System;
using System.Collections.Generic;
using CaptureThem.Core.Interfaces;

namespace CaptureThem.Core.Logic;

/// <summary>
/// Thread-safe tick-based negative cache and fallback search coordinator for prisoner bed availability.
/// Throttles repeated bed searches on maps where prisoner beds were recently exhausted.
/// </summary>
public sealed class PrisonerBedCache : IPrisonerBedCache
{
    /// <summary>
    /// Default duration in game ticks to throttle subsequent bed searches on a map where no prisoner beds were found.
    /// 250 ticks corresponds to roughly 4.16 seconds at 1x speed.
    /// </summary>
    public const int DefaultThrottleTicks = 250;

    private readonly Func<int> tickProvider;
    private readonly int throttleTicks;
    private readonly Dictionary<int, int> noBedUntilTickByMapId = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="PrisonerBedCache"/> class.
    /// </summary>
    /// <param name="tickProvider">Delegate returning the current game tick.</param>
    /// <param name="throttleTicks">Number of ticks before a negative cache entry expires. Must be non-negative.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="tickProvider"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="throttleTicks"/> is negative.</exception>
    public PrisonerBedCache(Func<int> tickProvider, int throttleTicks = DefaultThrottleTicks)
    {
        this.tickProvider = tickProvider ?? throw new ArgumentNullException(nameof(tickProvider));
        if (throttleTicks < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(throttleTicks), "Throttle ticks must be non-negative.");
        }

        this.throttleTicks = throttleTicks;
    }

    /// <inheritdoc />
    /// <remarks>
    /// <b>Time Complexity:</b> O(1) average dictionary lookup.
    /// <b>Space Complexity:</b> O(M) where M is the number of active maps currently throttled.
    /// </remarks>
    public bool HasKnownAvailableBed(int? mapId)
    {
        if (!mapId.HasValue)
        {
            return true;
        }

        lock (noBedUntilTickByMapId)
        {
            if (noBedUntilTickByMapId.TryGetValue(mapId.Value, out var untilTick))
            {
                var currentTick = tickProvider();
                if (currentTick < untilTick)
                {
                    return false;
                }

                noBedUntilTickByMapId.Remove(mapId.Value);
            }
        }

        return true;
    }

    /// <inheritdoc />
    public void RegisterNoBedFound(int mapId)
    {
        lock (noBedUntilTickByMapId)
        {
            var currentTick = tickProvider();
            noBedUntilTickByMapId[mapId] = currentTick + throttleTicks;
        }
    }

    /// <inheritdoc />
    public void RecordSearchResult(int? mapId, bool bedFound)
    {
        if (!mapId.HasValue)
        {
            return;
        }

        if (bedFound)
        {
            lock (noBedUntilTickByMapId)
            {
                noBedUntilTickByMapId.Remove(mapId.Value);
            }
        }
        else
        {
            RegisterNoBedFound(mapId.Value);
        }
    }

    /// <inheritdoc />
    public void Invalidate(int? mapId = null)
    {
        lock (noBedUntilTickByMapId)
        {
            if (mapId.HasValue)
            {
                noBedUntilTickByMapId.Remove(mapId.Value);
            }
            else
            {
                noBedUntilTickByMapId.Clear();
            }
        }
    }

    /// <inheritdoc />
    public TBed? FindBedWithFallback<TBed>(int? mapId, bool allowFallback, Func<bool, TBed?> searchBed)
        where TBed : class
    {
        ArgumentNullException.ThrowIfNull(searchBed);

        var primaryBed = searchBed(false);
        if (primaryBed != null || !allowFallback)
        {
            RecordSearchResult(mapId, primaryBed != null);
            return primaryBed;
        }

        var fallbackBed = searchBed(true);
        RecordSearchResult(mapId, fallbackBed != null);
        return fallbackBed;
    }
}
