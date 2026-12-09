using System;
using System.Collections.Generic;
using CaptureThem.Core.Interfaces;
using CaptureThem.Core.Models;

namespace CaptureThem.Core.Logic;

/// <summary>
/// Pure-logic coordinator for detecting hostile colony raids and orchestrating post-raid automated capture designation.
/// </summary>
public sealed class AutoCaptureCoordinator : IRaidDetectionPolicy
{
    private readonly Func<ICaptureSettingsService> settingsAccessor;

    /// <summary>
    /// Initializes a new instance of the <see cref="AutoCaptureCoordinator"/> class.
    /// </summary>
    /// <param name="settingsAccessor">Delegate providing the active <see cref="ICaptureSettingsService"/>.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="settingsAccessor"/> is <c>null</c>.</exception>
    public AutoCaptureCoordinator(Func<ICaptureSettingsService> settingsAccessor)
    {
        this.settingsAccessor = settingsAccessor ?? throw new ArgumentNullException(nameof(settingsAccessor));
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="AutoCaptureCoordinator"/> class with a fixed settings instance.
    /// </summary>
    /// <param name="settingsService">The settings service instance.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="settingsService"/> is <c>null</c>.</exception>
    public AutoCaptureCoordinator(ICaptureSettingsService settingsService)
        : this(settingsService != null ? () => settingsService : throw new ArgumentNullException(nameof(settingsService)))
    {
    }

    /// <inheritdoc />
    public bool IsRaidJobTypeName(string? lordJobTypeName)
    {
        if (string.IsNullOrEmpty(lordJobTypeName))
        {
            return false;
        }

        return lordJobTypeName.Contains("AssaultColony", StringComparison.Ordinal) ||
               lordJobTypeName.Contains("Siege", StringComparison.Ordinal) ||
               lordJobTypeName.Contains("StageThenAttack", StringComparison.Ordinal) ||
               lordJobTypeName.Contains("HateChant", StringComparison.Ordinal) ||
               lordJobTypeName.Contains("PsychicRitualRepeating", StringComparison.Ordinal);
    }

    /// <inheritdoc />
    public bool IsHostileColonyRaid(RaidLordSnapshot? lord)
    {
        if (lord == null || !lord.HasMap || !lord.HasFaction || !lord.IsHostileToPlayer)
        {
            return false;
        }

        return lord.IsKnownRaidJobType || IsRaidJobTypeName(lord.LordJobTypeName);
    }

    /// <inheritdoc />
    /// <remarks>
    /// <b>Time Complexity:</b> O(R) where R is the number of raiders owned by the lord (short-circuits on first mobile raider).
    /// <b>Space Complexity:</b> O(1).
    /// </remarks>
    public bool AreAllRaidersIncapacitated(IReadOnlyList<RaidPawnSnapshot>? ownedPawns)
    {
        if (ownedPawns == null)
        {
            return false;
        }

        for (var i = 0; i < ownedPawns.Count; i++)
        {
            if (ownedPawns[i].IsMobile)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Evaluates spawned pawns on a map and designates eligible downed hostile pawns for capture.
    /// </summary>
    /// <typeparam name="TPawn">The pawn reference type.</typeparam>
    /// <typeparam name="TFaction">The faction reference type.</typeparam>
    /// <param name="hasMap">Whether the map context is valid.</param>
    /// <param name="spawnedPawns">The list of spawned pawns on the map.</param>
    /// <param name="raidFaction">Optional specific raid faction to filter by, or <c>null</c> to include all hostile factions.</param>
    /// <param name="getFaction">Delegate extracting a pawn's faction.</param>
    /// <param name="isHostileToPlayer">Delegate evaluating whether a faction is hostile to the player.</param>
    /// <param name="canDesignate">Delegate evaluating whether a pawn is eligible for capture designation.</param>
    /// <param name="designate">Action placing the capture designation on an eligible pawn.</param>
    /// <param name="notifyDesignated">Optional callback invoked with the count of designated pawns when greater than zero.</param>
    /// <returns>The total number of pawns newly designated for capture.</returns>
    /// <remarks>
    /// <b>Time Complexity:</b> O(P) where P is the number of spawned pawns on the map.
    /// <b>Space Complexity:</b> O(1) auxiliary space.
    /// </remarks>
    public int AutoCaptureDownedEnemies<TPawn, TFaction>(
        bool hasMap,
        IReadOnlyList<TPawn>? spawnedPawns,
        TFaction? raidFaction,
        Func<TPawn, TFaction?> getFaction,
        Func<TFaction, bool> isHostileToPlayer,
        Func<TPawn, bool> canDesignate,
        Action<TPawn> designate,
        Action<int>? notifyDesignated = null)
        where TPawn : class
        where TFaction : class
    {
        ArgumentNullException.ThrowIfNull(getFaction);
        ArgumentNullException.ThrowIfNull(isHostileToPlayer);
        ArgumentNullException.ThrowIfNull(canDesignate);
        ArgumentNullException.ThrowIfNull(designate);

        if (!hasMap || !settingsAccessor().AutoCaptureDownedEnemiesAfterRaid || spawnedPawns == null)
        {
            return 0;
        }

        var factionComparer = EqualityComparer<TFaction>.Default;
        var designatedCount = 0;

        for (var i = 0; i < spawnedPawns.Count; i++)
        {
            var pawn = spawnedPawns[i];
            if (pawn == null)
            {
                continue;
            }

            var faction = getFaction(pawn);
            if (faction == null)
            {
                continue;
            }

            if (raidFaction != null && !factionComparer.Equals(faction, raidFaction))
            {
                continue;
            }

            if (!isHostileToPlayer(faction))
            {
                continue;
            }

            if (canDesignate(pawn))
            {
                designate(pawn);
                designatedCount++;
            }
        }

        if (designatedCount > 0)
        {
            notifyDesignated?.Invoke(designatedCount);
        }

        return designatedCount;
    }

    /// <summary>
    /// Handles a raid transitioning into fleeing state and triggers auto-capture if enabled and the lord is a hostile colony raid.
    /// </summary>
    /// <param name="lord">Snapshot of the fleeing lord.</param>
    /// <param name="executeAutoCapture">Callback executing auto-capture for the raid's map and faction.</param>
    /// <returns>The number of pawns designated, or <c>0</c> if auto-capture is disabled or the raid did not qualify.</returns>
    public int HandleRaidFleeing(RaidLordSnapshot? lord, Func<int> executeAutoCapture)
    {
        return ExecuteIfHostileRaidConcluded(lord, executeAutoCapture);
    }

    /// <summary>
    /// Handles a pawn in a raid being downed and triggers auto-capture if enabled and all raiders in the hostile raid are now incapacitated.
    /// </summary>
    /// <param name="lord">Snapshot of the raid lord, including its owned pawns.</param>
    /// <param name="executeAutoCapture">Callback executing auto-capture for the raid's map and faction.</param>
    /// <returns>The number of pawns designated, or <c>0</c> if auto-capture is disabled, raiders remain mobile, or the lord did not qualify.</returns>
    public int HandleRaidPawnDowned(RaidLordSnapshot? lord, Func<int> executeAutoCapture)
    {
        ArgumentNullException.ThrowIfNull(executeAutoCapture);

        if (!settingsAccessor().AutoCaptureDownedEnemiesAfterRaid || !IsHostileColonyRaid(lord))
        {
            return 0;
        }

        if (!AreAllRaidersIncapacitated(lord!.OwnedPawns))
        {
            return 0;
        }

        return executeAutoCapture();
    }

    /// <summary>
    /// Handles a raid lord being destroyed and triggers auto-capture if enabled and the lord is a hostile colony raid.
    /// </summary>
    /// <param name="lord">Snapshot of the destroyed lord.</param>
    /// <param name="executeAutoCapture">Callback executing auto-capture for the raid's map and faction.</param>
    /// <returns>The number of pawns designated, or <c>0</c> if auto-capture is disabled or the lord did not qualify.</returns>
    public int HandleRaidLordDestroyed(RaidLordSnapshot? lord, Func<int> executeAutoCapture)
    {
        return ExecuteIfHostileRaidConcluded(lord, executeAutoCapture);
    }

    private int ExecuteIfHostileRaidConcluded(RaidLordSnapshot? lord, Func<int> executeAutoCapture)
    {
        ArgumentNullException.ThrowIfNull(executeAutoCapture);

        if (!settingsAccessor().AutoCaptureDownedEnemiesAfterRaid || !IsHostileColonyRaid(lord))
        {
            return 0;
        }

        return executeAutoCapture();
    }
}
