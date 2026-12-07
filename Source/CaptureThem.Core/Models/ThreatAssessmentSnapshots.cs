namespace CaptureThem.Core.Models;

/// <summary>
/// Immutable snapshot describing the target pawn being evaluated for proximate threats.
/// </summary>
/// <param name="IsSpawned">Whether the target pawn is currently spawned on a map.</param>
/// <param name="HasMap">Whether the target pawn has a valid map reference.</param>
/// <param name="IsFogged">Whether the target's cell is fogged.</param>
/// <param name="Position">The target's horizontal map coordinate.</param>
public readonly record struct ThreatTargetSnapshot(
    bool IsSpawned,
    bool HasMap,
    bool IsFogged,
    CellCoordinate Position);

/// <summary>
/// Immutable snapshot describing a potential hostile attacker evaluated during threat assessment.
/// </summary>
/// <param name="IsThreatDisabled">Whether the attacker's threat status is currently disabled.</param>
/// <param name="HasMap">Whether the attacker has a valid map reference.</param>
/// <param name="IsFogged">Whether the attacker's cell is fogged.</param>
/// <param name="Position">The attacker's horizontal map coordinate.</param>
public readonly record struct PotentialAttackerSnapshot(
    bool IsThreatDisabled,
    bool HasMap,
    bool IsFogged,
    CellCoordinate Position);
