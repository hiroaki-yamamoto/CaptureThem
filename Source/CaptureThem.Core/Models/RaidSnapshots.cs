using System.Collections.Generic;

namespace CaptureThem.Core.Models;

/// <summary>
/// Immutable snapshot describing a pawn owned by a raid group.
/// </summary>
/// <param name="IsSpawned">Whether the pawn is currently spawned.</param>
/// <param name="IsDowned">Whether the pawn is downed.</param>
/// <param name="IsDead">Whether the pawn is dead.</param>
public readonly record struct RaidPawnSnapshot(
    bool IsSpawned,
    bool IsDowned,
    bool IsDead)
{
    /// <summary>
    /// Gets a value indicating whether the raider is still active and mobile.
    /// </summary>
    public bool IsMobile => IsSpawned && !IsDowned && !IsDead;
}

/// <summary>
/// Immutable snapshot describing a RimWorld Lord group for hostile colony raid evaluation.
/// </summary>
/// <param name="HasMap">Whether the lord has a valid map reference.</param>
/// <param name="HasFaction">Whether the lord has a non-null faction.</param>
/// <param name="IsHostileToPlayer">Whether the lord's faction is hostile to the player.</param>
/// <param name="LordJobTypeName">The runtime type name of the lord's active job, if any.</param>
/// <param name="OwnedPawns">Optional snapshot of pawns currently owned by the lord.</param>
/// <param name="IsKnownRaidJobType">Whether the lord job is a known RimWorld raid job type (including subclasses).</param>
public sealed record RaidLordSnapshot(
    bool HasMap,
    bool HasFaction,
    bool IsHostileToPlayer,
    string? LordJobTypeName,
    IReadOnlyList<RaidPawnSnapshot>? OwnedPawns = null,
    bool IsKnownRaidJobType = false);
