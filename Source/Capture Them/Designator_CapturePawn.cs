using System;
using CaptureThem.Core.Logic;
using CaptureThem.Interfaces;
using CaptureThem.Services;
using RimWorld;
using UnityEngine;
using Verse;

namespace CaptureThem;

/// <summary>
/// Designator tool that allows players to mark downed foreign pawns for capture.
/// Delegates validation, notifications, designation operations, and cell iteration flow to dedicated services and coordinators.
/// </summary>
public class Designator_CapturePawn : Designator
{
    private readonly ICaptureDesignationService designationService;
    private readonly ICaptureEligibilityService eligibilityService;
    private readonly ICaptureNotificationService notificationService;
    private readonly CaptureDesignatorCoordinator coordinator;

    /// <summary>
    /// Initializes a new instance of the <see cref="Designator_CapturePawn"/> class using global default services.
    /// </summary>
    public Designator_CapturePawn()
        : this(
            CaptureThemServices.DesignationService,
            CaptureThemServices.EligibilityService,
            CaptureThemServices.NotificationService)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="Designator_CapturePawn"/> class with custom services.
    /// </summary>
    /// <param name="designationService">The designation management service.</param>
    /// <param name="eligibilityService">The eligibility evaluation service.</param>
    /// <param name="notificationService">The notification and messaging service.</param>
    /// <param name="coordinator">Optional pure designator workflow coordinator override.</param>
    public Designator_CapturePawn(
        ICaptureDesignationService designationService,
        ICaptureEligibilityService eligibilityService,
        ICaptureNotificationService notificationService,
        CaptureDesignatorCoordinator? coordinator = null)
    {
        this.designationService = designationService ?? throw new ArgumentNullException(nameof(designationService));
        this.eligibilityService = eligibilityService ?? throw new ArgumentNullException(nameof(eligibilityService));
        this.notificationService = notificationService ?? throw new ArgumentNullException(nameof(notificationService));
        this.coordinator = coordinator ?? new CaptureDesignatorCoordinator();

        defaultLabel = "DesignatorCapturePawn".Translate();
        defaultDesc = "DesignatorCapturePawnDesc".Translate();
        icon = ContentFinder<Texture2D>.Get("CapturePawnGizmo");
        useMouseIcon = true;
        soundSucceeded = SoundDefOf.Designate_Haul;
        hotKey = KeyBindingDefOf.Misc1;
    }

    /// <inheritdoc />
    protected override DesignationDef Designation => designationService.DesignationDef;

    /// <inheritdoc />
    public override DrawStyleCategoryDef DrawStyleCategory => DrawStyleCategoryDefOf.Orders;

    /// <inheritdoc />
    public override AcceptanceReport CanDesignateCell(IntVec3 loc)
    {
        return eligibilityService.CanDesignateCell(loc, Map);
    }

    /// <inheritdoc />
    public override AcceptanceReport CanDesignateThing(Thing t)
    {
        return eligibilityService.CanDesignateThing(t, Map);
    }

    /// <inheritdoc />
    public override void DesignateSingleCell(IntVec3 c)
    {
        coordinator.DesignateCell(
            thingsInCell: c.GetThingList(Map),
            isPawn: static thing => thing is Pawn,
            canDesignate: thing => CanDesignateThing(thing).Accepted,
            designateThing: DesignateThing);
    }

    /// <inheritdoc />
    public override void DesignateThing(Thing t)
    {
        coordinator.DesignateThing(
            thing: t,
            isPawn: t is Pawn,
            warnIfAngerFaction: thing => notificationService.WarnIfCapturingWillAngerFaction((Pawn)thing),
            designate: thing => designationService.Designate(thing, Map));
    }
}
