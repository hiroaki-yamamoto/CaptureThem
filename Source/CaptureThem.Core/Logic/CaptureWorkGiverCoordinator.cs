using System;

namespace CaptureThem.Core.Logic;

/// <summary>
/// Pure-logic workflow coordinator for prisoner capture WorkGiver decisions.
/// Encapsulates skip throttling, threat checks, bed lookup/reservation, notification triggers, and job creation flow.
/// </summary>
public sealed class CaptureWorkGiverCoordinator
{
    /// <summary>
    /// Default radial distance in map cells used to detect proximate threats around a downed target.
    /// </summary>
    public const float DefaultThreatDetectionRadius = 40f;

    private readonly float threatDetectionRadius;

    /// <summary>
    /// Initializes a new instance of the <see cref="CaptureWorkGiverCoordinator"/> class.
    /// </summary>
    /// <param name="threatDetectionRadius">Horizontal radius in map cells for danger detection.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="threatDetectionRadius"/> is negative.</exception>
    public CaptureWorkGiverCoordinator(float threatDetectionRadius = DefaultThreatDetectionRadius)
    {
        if (threatDetectionRadius < 0f)
        {
            throw new ArgumentOutOfRangeException(nameof(threatDetectionRadius), "Threat detection radius must be non-negative.");
        }

        this.threatDetectionRadius = threatDetectionRadius;
    }

    /// <summary>
    /// Gets the configured horizontal threat detection radius in map cells.
    /// </summary>
    public float ThreatDetectionRadius => threatDetectionRadius;

    /// <summary>
    /// Determines whether the WorkGiver should skip scanning work on the current map.
    /// </summary>
    /// <param name="hasSpawnedDesignation">Whether any capture designation exists on the map.</param>
    /// <param name="forced">Whether the work scan was explicitly forced by the player.</param>
    /// <param name="hasKnownAvailableBed">Lazy predicate evaluating whether a prisoner bed may be available.</param>
    /// <returns><c>true</c> if the WorkGiver should skip scanning; otherwise, <c>false</c>.</returns>
    public bool ShouldSkip(bool hasSpawnedDesignation, bool forced, Func<bool> hasKnownAvailableBed)
    {
        ArgumentNullException.ThrowIfNull(hasKnownAvailableBed);

        if (!hasSpawnedDesignation)
        {
            return true;
        }

        if (!forced && !hasKnownAvailableBed())
        {
            return true;
        }

        return false;
    }

    /// <summary>
    /// Evaluates whether a capturer has a valid capture job for a candidate target.
    /// </summary>
    /// <typeparam name="TBed">The bed reference type.</typeparam>
    /// <param name="isEligible">Whether the target passes capture work eligibility checks.</param>
    /// <param name="isDangerNear">Predicate checking for danger within the provided radius.</param>
    /// <param name="findBed">Delegate searching for a prisoner bed (parameter indicates whether fallback beds are allowed).</param>
    /// <param name="canReserveBed">Predicate verifying whether the capturer can reserve the found bed.</param>
    /// <param name="notifyNoBedAvailable">Callback invoked when no prisoner bed is found.</param>
    /// <param name="allowFallback">Whether fallback bed search is permitted (e.g., for player-forced jobs).</param>
    /// <returns><c>true</c> if a valid capture job can be assigned; otherwise, <c>false</c>.</returns>
    public bool HasJobOnThing<TBed>(
        bool isEligible,
        Func<float, bool> isDangerNear,
        Func<bool, TBed?> findBed,
        Func<TBed, bool> canReserveBed,
        Action notifyNoBedAvailable,
        bool allowFallback = false)
        where TBed : class
    {
        ArgumentNullException.ThrowIfNull(isDangerNear);
        ArgumentNullException.ThrowIfNull(findBed);
        ArgumentNullException.ThrowIfNull(canReserveBed);
        ArgumentNullException.ThrowIfNull(notifyNoBedAvailable);

        if (!isEligible)
        {
            return false;
        }

        if (isDangerNear(threatDetectionRadius))
        {
            return false;
        }

        var bed = findBed(allowFallback);
        if (bed != null)
        {
            return canReserveBed(bed);
        }

        notifyNoBedAvailable();
        return false;
    }

    /// <summary>
    /// Creates a capture job for a candidate target if it is a valid pawn and a destination prisoner bed is found.
    /// </summary>
    /// <typeparam name="TBed">The bed reference type.</typeparam>
    /// <typeparam name="TJob">The job reference type.</typeparam>
    /// <param name="isPawn">Whether the target thing is a pawn.</param>
    /// <param name="findBed">Delegate searching for the destination bed (parameter indicates whether fallback beds are allowed).</param>
    /// <param name="createJob">Factory creating the capture job from the resolved non-null destination bed.</param>
    /// <param name="allowFallback">Whether fallback bed search is permitted (e.g., for player-forced jobs).</param>
    /// <returns>The created job, or <c>null</c> if the target is not a pawn or no destination bed could be found.</returns>
    public TJob? CreateJobOnThing<TBed, TJob>(
        bool isPawn,
        Func<bool, TBed?> findBed,
        Func<TBed, TJob?> createJob,
        bool allowFallback = false)
        where TBed : class
        where TJob : class
    {
        ArgumentNullException.ThrowIfNull(findBed);
        ArgumentNullException.ThrowIfNull(createJob);

        if (!isPawn)
        {
            return null;
        }

        var destinationBed = findBed(allowFallback);
        if (destinationBed == null)
        {
            return null;
        }

        return createJob(destinationBed);
    }
}
