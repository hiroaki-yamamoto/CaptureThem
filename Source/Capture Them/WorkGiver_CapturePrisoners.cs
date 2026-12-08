using System;
using System.Collections.Generic;
using CaptureThem.Core.Logic;
using CaptureThem.Interfaces;
using CaptureThem.Services;
using RimWorld;
using Verse;
using Verse.AI;

namespace CaptureThem;

/// <summary>
/// WorkGiver responsible for scanning, filtering, and assigning capture jobs to eligible colonists.
/// Delegates decision workflows to <see cref="CaptureWorkGiverCoordinator"/> and RimWorld operations to specialized services.
/// </summary>
public class WorkGiver_CapturePrisoners : WorkGiver_RescueDowned
{
    private readonly ICaptureDesignationService designationService;
    private readonly ICaptureEligibilityService eligibilityService;
    private readonly IThreatAssessmentService threatAssessmentService;
    private readonly IPrisonerBedAssignmentService bedAssignmentService;
    private readonly ICaptureNotificationService notificationService;
    private readonly ICaptureJobFactory jobFactory;
    private readonly CaptureWorkGiverCoordinator coordinator;

    /// <summary>
    /// Initializes a new instance of the <see cref="WorkGiver_CapturePrisoners"/> class using global default services.
    /// Required for RimWorld reflection instantiation via XML defs.
    /// </summary>
    public WorkGiver_CapturePrisoners()
        : this(
            CaptureThemServices.DesignationService,
            CaptureThemServices.EligibilityService,
            CaptureThemServices.ThreatAssessmentService,
            CaptureThemServices.BedAssignmentService,
            CaptureThemServices.NotificationService,
            CaptureThemServices.JobFactory)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="WorkGiver_CapturePrisoners"/> class with custom services.
    /// </summary>
    /// <param name="designationService">The designation service.</param>
    /// <param name="eligibilityService">The eligibility service.</param>
    /// <param name="threatAssessmentService">The threat assessment service.</param>
    /// <param name="bedAssignmentService">The bed assignment service.</param>
    /// <param name="notificationService">The notification service.</param>
    /// <param name="jobFactory">The job factory.</param>
    /// <param name="coordinator">Optional pure workflow coordinator override.</param>
    public WorkGiver_CapturePrisoners(
        ICaptureDesignationService designationService,
        ICaptureEligibilityService eligibilityService,
        IThreatAssessmentService threatAssessmentService,
        IPrisonerBedAssignmentService bedAssignmentService,
        ICaptureNotificationService notificationService,
        ICaptureJobFactory jobFactory,
        CaptureWorkGiverCoordinator? coordinator = null)
    {
        this.designationService = designationService ?? throw new ArgumentNullException(nameof(designationService));
        this.eligibilityService = eligibilityService ?? throw new ArgumentNullException(nameof(eligibilityService));
        this.threatAssessmentService = threatAssessmentService ?? throw new ArgumentNullException(nameof(threatAssessmentService));
        this.bedAssignmentService = bedAssignmentService ?? throw new ArgumentNullException(nameof(bedAssignmentService));
        this.notificationService = notificationService ?? throw new ArgumentNullException(nameof(notificationService));
        this.jobFactory = jobFactory ?? throw new ArgumentNullException(nameof(jobFactory));
        this.coordinator = coordinator ?? new CaptureWorkGiverCoordinator();
    }

    /// <inheritdoc />
    public override bool ShouldSkip(Pawn pawn, bool forced = false)
    {
        return coordinator.ShouldSkip(
            hasSpawnedDesignation: designationService.AnySpawnedDesignation(pawn.Map),
            forced: forced,
            hasKnownAvailableBed: () => bedAssignmentService.HasKnownAvailableBed(pawn.Map));
    }

    /// <inheritdoc />
    public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn)
    {
        return designationService.GetDesignatedThings(pawn.Map);
    }

    /// <inheritdoc />
    public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false)
    {
        var isEligible = eligibilityService.IsEligibleForCaptureWork(pawn, t, forced);
        if (!isEligible)
        {
            return false;
        }

        var victim = (Pawn)t;
        return coordinator.HasJobOnThing(
            isEligible: true,
            isDangerNear: radius => threatAssessmentService.IsDangerNear(pawn, victim, radius),
            findBed: allowFallback => bedAssignmentService.FindBedFor(victim, pawn, allowFallback),
            canReserveBed: bed => bedAssignmentService.CanReserveBed(pawn, bed, forced),
            notifyNoBedAvailable: () => notificationService.NotifyNoPrisonerBedAvailable(victim),
            allowFallback: forced);
    }

    /// <inheritdoc />
    public override Job? JobOnThing(Pawn pawn, Thing t, bool forced = false)
    {
        var victim = t as Pawn;
        return coordinator.CreateJobOnThing(
            isPawn: victim != null,
            findBed: allowFallback => bedAssignmentService.FindBedFor(victim!, pawn, allowFallback),
            createJob: destinationBed => jobFactory.CreateCaptureJob(pawn, victim!, destinationBed),
            allowFallback: forced);
    }
}
