namespace CaptureThem.Core.Models;

/// <summary>
/// Immutable snapshot of pawn attributes required to evaluate whether the pawn can be designated for capture.
/// </summary>
/// <param name="HasHealth">Whether the pawn has a non-null health tracker.</param>
/// <param name="IsDowned">Whether the pawn is currently downed.</param>
/// <param name="IsPlayerFaction">Whether the pawn belongs to the player's faction.</param>
/// <param name="IsInBed">Whether the pawn is currently in a bed.</param>
/// <param name="IsPrisonerOfColony">Whether the pawn is already a prisoner of the colony.</param>
/// <param name="IsHumanlike">Whether the pawn's race is humanlike.</param>
/// <param name="IsShambler">Whether the pawn is an Anomaly shambler.</param>
/// <param name="HasCaptureDesignation">Whether the pawn already has an active capture designation.</param>
public readonly record struct PawnDesignationSnapshot(
    bool HasHealth,
    bool IsDowned,
    bool IsPlayerFaction,
    bool IsInBed,
    bool IsPrisonerOfColony,
    bool IsHumanlike,
    bool IsShambler,
    bool HasCaptureDesignation);

/// <summary>
/// Immutable snapshot of a map cell used to evaluate cell-level capture designation.
/// </summary>
/// <param name="HasMap">Whether the map context is non-null.</param>
/// <param name="InBounds">Whether the cell lies within map boundaries.</param>
/// <param name="IsFogged">Whether the cell is currently hidden by fog of war.</param>
/// <param name="FirstPawn">Snapshot of the first pawn occupying the cell, if any.</param>
public readonly record struct CellDesignationSnapshot(
    bool HasMap,
    bool InBounds,
    bool IsFogged,
    PawnDesignationSnapshot? FirstPawn);

/// <summary>
/// Immutable snapshot of capturer and target state used to evaluate AI capture work eligibility.
/// </summary>
/// <param name="HasCapturer">Whether a non-null capturer pawn is provided.</param>
/// <param name="IsPawn">Whether the target thing is a pawn.</param>
/// <param name="HasHealth">Whether the target pawn has a non-null health tracker.</param>
/// <param name="IsDowned">Whether the target pawn is downed.</param>
/// <param name="IsSameFactionAsCapturer">Whether the target shares the capturer's faction.</param>
/// <param name="IsShambler">Whether the target is an Anomaly shambler.</param>
/// <param name="HasCaptureDesignation">Whether the target currently carries the capture designation.</param>
/// <param name="IsInBed">Whether the target is already in a bed.</param>
/// <param name="CanCapturerReserve">Whether the capturer can reserve the target pawn.</param>
public readonly record struct CaptureWorkEligibilitySnapshot(
    bool HasCapturer,
    bool IsPawn,
    bool HasHealth,
    bool IsDowned,
    bool IsSameFactionAsCapturer,
    bool IsShambler,
    bool HasCaptureDesignation,
    bool IsInBed,
    bool CanCapturerReserve);

/// <summary>
/// Immutable snapshot of victim attributes used to determine whether designating them will anger their faction.
/// </summary>
/// <param name="HasFaction">Whether the victim belongs to a non-null faction.</param>
/// <param name="IsPlayerFaction">Whether the victim belongs to the player's faction.</param>
/// <param name="IsFactionHidden">Whether the victim's faction is hidden.</param>
/// <param name="IsHostileToPlayer">Whether the victim's faction is already hostile to the player.</param>
/// <param name="IsPrisonerOfColony">Whether the victim is already a prisoner of the colony.</param>
/// <param name="IsHumanlike">Whether the victim is humanlike.</param>
public readonly record struct FactionWarningSnapshot(
    bool HasFaction,
    bool IsPlayerFaction,
    bool IsFactionHidden,
    bool IsHostileToPlayer,
    bool IsPrisonerOfColony,
    bool IsHumanlike);
