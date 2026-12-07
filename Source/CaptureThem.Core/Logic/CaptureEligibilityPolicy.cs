using System;
using CaptureThem.Core.Interfaces;
using CaptureThem.Core.Models;

namespace CaptureThem.Core.Logic;

/// <summary>
/// Default pure-logic implementation of <see cref="ICaptureEligibilityPolicy"/>.
/// Encapsulates cell designation, pawn designation, and capture work eligibility rules independent of RimWorld engine types.
/// </summary>
public sealed class CaptureEligibilityPolicy : ICaptureEligibilityPolicy
{
    /// <summary>
    /// Localization key returned when a designated cell does not contain an eligible humanlike pawn.
    /// </summary>
    public const string MustDesignateDownedForeignPawnKey = "MessageMustDesignateDownedForeignPawn";

    /// <inheritdoc />
    public CaptureAcceptance CanDesignateCell(CellDesignationSnapshot cell)
    {
        if (!cell.HasMap || !cell.InBounds || cell.IsFogged)
        {
            return CaptureAcceptance.Reject();
        }

        if (cell.FirstPawn is not { } firstPawn || !firstPawn.IsHumanlike || firstPawn.IsShambler)
        {
            return CaptureAcceptance.Reject(MustDesignateDownedForeignPawnKey);
        }

        return CanDesignatePawn(firstPawn);
    }

    /// <inheritdoc />
    public CaptureAcceptance CanDesignatePawn(PawnDesignationSnapshot? pawn)
    {
        if (pawn is not { } value || value.HasCaptureDesignation)
        {
            return CaptureAcceptance.Reject();
        }

        var eligible =
            value.HasHealth &&
            value.IsDowned &&
            !value.IsPlayerFaction &&
            !value.IsInBed &&
            !value.IsPrisonerOfColony &&
            value.IsHumanlike &&
            !value.IsShambler;

        return eligible ? CaptureAcceptance.Accept() : CaptureAcceptance.Reject();
    }

    /// <inheritdoc />
    public bool IsEligibleForCaptureWork(CaptureWorkEligibilitySnapshot target)
    {
        return IsEligibleForCaptureWork(target, canCapturerReserve: null);
    }

    /// <inheritdoc />
    public bool IsEligibleForCaptureWork(CaptureWorkEligibilitySnapshot target, Func<bool>? canCapturerReserve)
    {
        if (!target.HasCapturer || !target.IsPawn || !target.HasHealth || !target.IsDowned)
        {
            return false;
        }

        if (target.IsSameFactionAsCapturer || target.IsShambler)
        {
            return false;
        }

        if (!target.HasCaptureDesignation || target.IsInBed)
        {
            return false;
        }

        return canCapturerReserve != null ? canCapturerReserve() : target.CanCapturerReserve;
    }
}
