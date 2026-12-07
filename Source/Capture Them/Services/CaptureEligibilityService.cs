using System;
using CaptureThem.Core.Interfaces;
using CaptureThem.Core.Logic;
using CaptureThem.Core.Models;
using CaptureThem.Interfaces;
using RimWorld;
using Verse;
using Verse.AI;

namespace CaptureThem.Services;

/// <summary>
/// RimWorld adapter implementing <see cref="ICaptureEligibilityService"/>.
/// Translates RimWorld map, pawn, and reservation state into pure snapshots and delegates
/// all eligibility rules to <see cref="ICaptureEligibilityPolicy"/> without duplicating policy decisions.
/// </summary>
public class CaptureEligibilityService : ICaptureEligibilityService
{
    private readonly Func<ICaptureDesignationService> designationServiceAccessor;
    private readonly ICaptureEligibilityPolicy policy;

    /// <summary>
    /// Initializes a new instance of the <see cref="CaptureEligibilityService"/> class.
    /// </summary>
    /// <param name="designationService">The designation service, or <c>null</c> to resolve via <see cref="CaptureThemServices"/>.</param>
    /// <param name="policy">Optional pure eligibility policy override.</param>
    public CaptureEligibilityService(
        ICaptureDesignationService? designationService = null,
        ICaptureEligibilityPolicy? policy = null)
    {
        designationServiceAccessor = designationService != null
            ? () => designationService
            : static () => CaptureThemServices.DesignationService;
        this.policy = policy ?? new CaptureEligibilityPolicy();
    }

    private ICaptureDesignationService DesignationService => designationServiceAccessor();

    /// <inheritdoc />
    public AcceptanceReport CanDesignateCell(IntVec3 loc, Map map)
    {
        var hasMap = map != null;
        var inBounds = hasMap && loc.InBounds(map);
        var isFogged = inBounds && loc.Fogged(map);
        PawnDesignationSnapshot? firstPawnSnapshot = null;

        if (inBounds && !isFogged)
        {
            var firstPawn = loc.GetFirstPawn(map);
            if (firstPawn != null)
            {
                firstPawnSnapshot = CreatePawnDesignationSnapshot(firstPawn, map!);
            }
        }

        var result = policy.CanDesignateCell(new CellDesignationSnapshot(hasMap, inBounds, isFogged, firstPawnSnapshot));
        return ToAcceptanceReport(result);
    }

    /// <inheritdoc />
    public AcceptanceReport CanDesignateThing(Thing thing, Map map)
    {
        if (thing is not Pawn pawn)
        {
            return ToAcceptanceReport(policy.CanDesignatePawn(null));
        }

        var snapshot = CreatePawnDesignationSnapshot(pawn, map);
        return ToAcceptanceReport(policy.CanDesignatePawn(snapshot));
    }

    /// <inheritdoc />
    public bool IsEligibleForCaptureWork(Pawn capturer, Thing target, bool forced)
    {
        var pawn = target as Pawn;
        var hasHealth = pawn?.health != null;
        var map = target?.Map ?? capturer?.Map;

        var snapshot = new CaptureWorkEligibilitySnapshot(
            HasCapturer: capturer != null,
            IsPawn: pawn != null,
            HasHealth: hasHealth,
            IsDowned: hasHealth && pawn!.Downed,
            IsSameFactionAsCapturer: capturer != null && pawn != null && pawn.Faction == capturer.Faction,
            IsShambler: pawn?.IsShambler == true,
            HasCaptureDesignation: target != null && DesignationService.HasDesignation(target, map),
            IsInBed: pawn != null && pawn.InBed(),
            CanCapturerReserve: false);

        return policy.IsEligibleForCaptureWork(
            snapshot,
            canCapturerReserve: () => capturer != null && pawn != null && capturer.CanReserve(pawn, 1, -1, null, forced));
    }

    private PawnDesignationSnapshot CreatePawnDesignationSnapshot(Pawn pawn, Map map)
    {
        var hasHealth = pawn.health != null;

        return new PawnDesignationSnapshot(
            HasHealth: hasHealth,
            IsDowned: hasHealth && pawn.Downed,
            IsPlayerFaction: pawn.Faction == Faction.OfPlayer,
            IsInBed: pawn.InBed(),
            IsPrisonerOfColony: pawn.IsPrisonerOfColony,
            IsHumanlike: pawn.RaceProps?.Humanlike == true,
            IsShambler: pawn.IsShambler,
            HasCaptureDesignation: DesignationService.HasDesignation(pawn, map));
    }

    private static AcceptanceReport ToAcceptanceReport(CaptureAcceptance acceptance)
    {
        if (acceptance.Accepted)
        {
            return true;
        }

        return string.IsNullOrEmpty(acceptance.ReasonKey)
            ? false
            : acceptance.ReasonKey.Translate();
    }
}
