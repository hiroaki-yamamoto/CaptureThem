using System;

namespace CaptureThem.Core.Interfaces;

/// <summary>
/// Pure tick-based negative cache and fallback search coordinator for prisoner bed availability.
/// </summary>
public interface IPrisonerBedCache
{
    /// <summary>
    /// Determines whether prisoner beds are considered potentially available on the specified map.
    /// </summary>
    /// <param name="mapId">The unique map identifier, or <c>null</c>.</param>
    /// <returns><c>true</c> if bed searches should proceed; <c>false</c> if throttled due to a recent failure.</returns>
    bool HasKnownAvailableBed(int? mapId);

    /// <summary>
    /// Registers that no prisoner bed was found on the specified map, starting the throttle window.
    /// </summary>
    /// <param name="mapId">The unique map identifier.</param>
    void RegisterNoBedFound(int mapId);

    /// <summary>
    /// Updates the cache based on the outcome of a bed search.
    /// Clears any negative cache entry when a bed is found, or starts throttling when no bed is found.
    /// </summary>
    /// <param name="mapId">The unique map identifier, or <c>null</c>.</param>
    /// <param name="bedFound"><c>true</c> if a bed was found; otherwise, <c>false</c>.</param>
    void RecordSearchResult(int? mapId, bool bedFound);

    /// <summary>
    /// Invalidates cached unavailability state for the specified map, or all maps when <paramref name="mapId"/> is <c>null</c>.
    /// </summary>
    /// <param name="mapId">The unique map identifier, or <c>null</c> to clear all maps.</param>
    void Invalidate(int? mapId = null);

    /// <summary>
    /// Executes a primary bed search with optional fallback search and updates the negative cache accordingly.
    /// </summary>
    /// <typeparam name="TBed">The bed reference type.</typeparam>
    /// <param name="mapId">The unique map identifier for cache tracking, or <c>null</c>.</param>
    /// <param name="allowFallback">Whether to execute a fallback search if the primary search returns <c>null</c>.</param>
    /// <param name="searchBed">Delegate taking a boolean (<c>false</c> for primary, <c>true</c> for fallback) and returning a bed or <c>null</c>.</param>
    /// <returns>The found bed, or <c>null</c> if none was found.</returns>
    TBed? FindBedWithFallback<TBed>(int? mapId, bool allowFallback, Func<bool, TBed?> searchBed)
        where TBed : class;
}
