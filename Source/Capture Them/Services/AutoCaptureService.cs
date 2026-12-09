using System;
using System.Collections.Generic;
using CaptureThem.Core.Logic;
using CaptureThem.Core.Models;
using CaptureThem.Interfaces;
using RimWorld;
using Verse;
using Verse.AI.Group;

namespace CaptureThem.Services;

/// <summary>
/// RimWorld adapter implementing <see cref="IAutoCaptureService"/>.
/// Translates RimWorld <see cref="Lord"/>, <see cref="Map"/>, and <see cref="Faction"/> instances into pure snapshots
/// and delegates raid detection, post-raid orchestration, and player notifications to dedicated services and coordinators.
/// </summary>
public class AutoCaptureService : IAutoCaptureService
{
    private readonly Func<Core.Interfaces.ICaptureSettingsService> settingsAccessor;
    private readonly Func<ICaptureEligibilityService> eligibilityServiceAccessor;
    private readonly Func<ICaptureDesignationService> designationServiceAccessor;
    private readonly Func<ICaptureNotificationService> notificationServiceAccessor;
    private readonly Func<Faction?, bool> isHostileToPlayerPredicate;
    private readonly AutoCaptureCoordinator coordinator;

    /// <summary>
    /// Initializes a new instance of the <see cref="AutoCaptureService"/> class.
    /// </summary>
    /// <param name="settingsService">Optional settings service override.</param>
    /// <param name="eligibilityService">Optional eligibility service override.</param>
    /// <param name="designationService">Optional designation service override.</param>
    /// <param name="isHostileToPlayerPredicate">Optional hostile faction evaluation predicate override.</param>
    /// <param name="notificationService">Optional notification service override.</param>
    public AutoCaptureService(
        ICaptureSettingsService? settingsService = null,
        ICaptureEligibilityService? eligibilityService = null,
        ICaptureDesignationService? designationService = null,
        Func<Faction?, bool>? isHostileToPlayerPredicate = null,
        ICaptureNotificationService? notificationService = null)
    {
        settingsAccessor = settingsService != null
            ? () => settingsService
            : static () => CaptureThemServices.SettingsService;

        eligibilityServiceAccessor = eligibilityService != null
            ? () => eligibilityService
            : static () => CaptureThemServices.EligibilityService;

        designationServiceAccessor = designationService != null
            ? () => designationService
            : static () => CaptureThemServices.DesignationService;

        notificationServiceAccessor = notificationService != null
            ? () => notificationService
            : static () => CaptureThemServices.NotificationService;

        this.isHostileToPlayerPredicate = isHostileToPlayerPredicate ?? IsHostileToPlayerDefault;
        coordinator = new AutoCaptureCoordinator(settingsAccessor);
    }

    private ICaptureEligibilityService EligibilityService => eligibilityServiceAccessor();
    private ICaptureDesignationService DesignationService => designationServiceAccessor();
    private ICaptureNotificationService NotificationService => notificationServiceAccessor();

    /// <inheritdoc />
    public bool IsHostileColonyRaid(Lord? lord)
    {
        return coordinator.IsHostileColonyRaid(CreateLordSnapshot(lord, SafeGetMap(lord), includeOwnedPawns: false));
    }

    /// <inheritdoc />
    public int AutoCaptureDownedEnemiesAfterRaid(Map? map, Faction? raidFaction = null)
    {
        return coordinator.AutoCaptureDownedEnemies(
            hasMap: map != null,
            spawnedPawns: map?.mapPawns?.AllPawnsSpawned,
            raidFaction: raidFaction,
            getFaction: static pawn => pawn.Faction,
            isHostileToPlayer: faction => isHostileToPlayerPredicate(faction),
            canDesignate: pawn => EligibilityService.CanDesignateThing(pawn, map!).Accepted,
            designate: pawn => DesignationService.Designate(pawn, map!),
            notifyDesignated: NotificationService.NotifyAutoCapturedEnemies);
    }

    /// <inheritdoc />
    public void NotifyRaidFleeing(Lord? lord)
    {
        HandleRaidEvent(lord, includeOwnedPawns: false, coordinator.HandleRaidFleeing);
    }

    /// <inheritdoc />
    public void NotifyRaidPawnDowned(Lord? lord, Pawn? downedPawn)
    {
        HandleRaidEvent(lord, includeOwnedPawns: true, coordinator.HandleRaidPawnDowned);
    }

    /// <inheritdoc />
    public void NotifyRaidLordDestroyed(Lord? lord)
    {
        HandleRaidEvent(lord, includeOwnedPawns: false, coordinator.HandleRaidLordDestroyed);
    }

    private void HandleRaidEvent(
        Lord? lord,
        bool includeOwnedPawns,
        Func<RaidLordSnapshot?, Func<int>, int> handler)
    {
        if (lord == null || !settingsAccessor().AutoCaptureDownedEnemiesAfterRaid)
        {
            return;
        }

        var map = SafeGetMap(lord);
        var snapshot = CreateLordSnapshot(lord, map, includeOwnedPawns: false);
        if (includeOwnedPawns && coordinator.IsHostileColonyRaid(snapshot))
        {
            snapshot = snapshot! with { OwnedPawns = CreateOwnedPawnSnapshots(lord.ownedPawns) };
        }

        handler(snapshot, () => AutoCaptureDownedEnemiesAfterRaid(map, lord.faction));
    }

    private RaidLordSnapshot? CreateLordSnapshot(Lord? lord, Map? map, bool includeOwnedPawns)
    {
        if (lord == null)
        {
            return null;
        }

        var job = lord.LordJob;
        var isKnownRaidJob = job is LordJob_AssaultColony
            or LordJob_Siege
            or LordJob_StageThenAttack
            or LordJob_SleepThenAssaultColony
            or LordJob_BossgroupAssaultColony
            or LordJob_HateChant
            or LordJob_PsychicRitualRepeating;

        var ownedPawns = includeOwnedPawns ? CreateOwnedPawnSnapshots(lord.ownedPawns) : null;

        return new RaidLordSnapshot(
            HasMap: map != null,
            HasFaction: lord.faction != null,
            IsHostileToPlayer: lord.faction != null && isHostileToPlayerPredicate(lord.faction),
            LordJobTypeName: job?.GetType().Name,
            OwnedPawns: ownedPawns,
            IsKnownRaidJobType: isKnownRaidJob);
    }

    private static IReadOnlyList<RaidPawnSnapshot>? CreateOwnedPawnSnapshots(List<Pawn>? rawPawns)
    {
        if (rawPawns == null)
        {
            return null;
        }

        var snapshots = new List<RaidPawnSnapshot>(rawPawns.Count);
        for (var i = 0; i < rawPawns.Count; i++)
        {
            var pawn = rawPawns[i];
            if (pawn != null)
            {
                snapshots.Add(new RaidPawnSnapshot(pawn.Spawned, pawn.Downed, pawn.Dead));
            }
        }

        return snapshots;
    }

    private static Map? SafeGetMap(Lord? lord)
    {
        if (lord == null)
        {
            return null;
        }

        try
        {
            return lord.Map;
        }
        catch
        {
            return null;
        }
    }

    private static bool IsHostileToPlayerDefault(Faction? faction)
    {
        if (faction == null)
        {
            return false;
        }

        try
        {
            var playerFaction = Find.FactionManager?.OfPlayer ?? Faction.OfPlayerSilentFail;
            return playerFaction != null && faction.HostileTo(playerFaction);
        }
        catch
        {
            return false;
        }
    }
}
