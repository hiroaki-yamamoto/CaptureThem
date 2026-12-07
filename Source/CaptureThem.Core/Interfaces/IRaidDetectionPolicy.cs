using System.Collections.Generic;
using CaptureThem.Core.Models;

namespace CaptureThem.Core.Interfaces;

/// <summary>
/// Pure domain policy for identifying hostile colony raids and evaluating raider mobility.
/// </summary>
public interface IRaidDetectionPolicy
{
    /// <summary>
    /// Determines whether the specified lord job type name represents a colony raid job.
    /// </summary>
    /// <param name="lordJobTypeName">The runtime type name of the lord job.</param>
    /// <returns><c>true</c> if the type name corresponds to a colony raid job; otherwise, <c>false</c>.</returns>
    bool IsRaidJobTypeName(string? lordJobTypeName);

    /// <summary>
    /// Determines whether the specified lord snapshot represents a hostile raid targeting a player colony.
    /// </summary>
    /// <param name="lord">The lord snapshot to evaluate.</param>
    /// <returns><c>true</c> if the lord is a hostile colony raid; otherwise, <c>false</c>.</returns>
    bool IsHostileColonyRaid(RaidLordSnapshot? lord);

    /// <summary>
    /// Determines whether all pawns in a raid group are incapacitated (none remain spawned, conscious, and alive).
    /// </summary>
    /// <param name="ownedPawns">The raid group's owned pawn snapshots.</param>
    /// <returns><c>true</c> if <paramref name="ownedPawns"/> is non-null and no pawn is mobile; otherwise, <c>false</c>.</returns>
    bool AreAllRaidersIncapacitated(IReadOnlyList<RaidPawnSnapshot>? ownedPawns);
}
