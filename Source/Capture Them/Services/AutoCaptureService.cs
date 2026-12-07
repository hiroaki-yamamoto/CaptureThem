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
/// and delegates raid detection and post-raid orchestration to <see cref="AutoCaptureCoordinator"/>.
/// </summary>
public class AutoCaptureService : IAutoCaptureService
{
    private readonly Func<ICaptureEligibilityService> eligibilityServiceAccessor;
    private readonly Func<ICaptureDesignationService> designationServiceAccessor;
    private readonly Func<Faction?, bool> isHostileToPlayerPredicate;
    private readonly AutoCaptureCoordinator coordinator;

    /// <summary>
    /// Initializes a new instance of the <see cref="AutoCaptureService"/> class.
    /// </summary>
    /// <param name="settingsService">Optional settings service override.</param>
    /// <param name="eligibilityService">Optional eligibility service override.</param>
    /// <param name="designationService">Optional designation service override.</param>
    /// <param name="isHostileToPlayerPredicate">Optional hostile faction evaluation predicate override.</param>
    public AutoCaptureService(
        ICaptureSettingsService? settingsService = null,
        ICaptureEligibilityService? eligibilityService = null,
        ICaptureDesignationService? designationService = null,
        Func<Faction?, bool>? isHostileToPlayerPredicate = null)
    {
        Func<Core.Interfaces.ICaptureSettingsService> settingsAccessor = settingsService != null
            ? () => settingsService
            : () => CaptureThemServices.SettingsService;

        eligibilityServiceAccessor = eligibilityService != null
            ? () => eligibilityService
            : () => CaptureThemServices.EligibilityService;

        designationServiceAccessor = designationService != null
            ? () => designationService
            : () => CaptureThemServices.DesignationService;

        this.isHostileToPlayerPredicate = isHostileToPlayerPredicate ?? IsHostileToPlayerDefault;
        coordinator = new AutoCaptureCoordinator(settingsAccessor);
    }

    private ICaptureEligibilityService EligibilityService => eligibilityServiceAccessor();
    private ICaptureDesignationService DesignationService => designationServiceAccessor();

    /// <inheritdoc />
    public bool IsHostileColonyRaid(Lord? lord)
    {
        return coordinator.IsHostileColonyRaid(CreateLordSnapshot(lord, includeOwnedPawns: false));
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
            notifyDesignated: NotifyAutoCapturedEnemies);
    }

    /// <inheritdoc />
    public void NotifyRaidFleeing(Lord? lord)
    {
        var map = SafeGetMap(lord);
        var snapshot = CreateLordSnapshot(lord, map, includeOwnedPawns: false);
        coordinator.HandleRaidFleeing(snapshot, () => AutoCaptureDownedEnemiesAfterRaid(map, lord?.faction));
    }

    /// <inheritdoc />
    public void NotifyRaidPawnDowned(Lord? lord, Pawn? downedPawn)
    {
        var map = SafeGetMap(lord);
        var snapshot = CreateLordSnapshot(lord, map, includeOwnedPawns: true);
        coordinator.HandleRaidPawnDowned(snapshot, () => AutoCaptureDownedEnemiesAfterRaid(map, lord?.faction));
    }

    /// <inheritdoc />
    public void NotifyRaidLordDestroyed(Lord? lord)
    {
        var map = SafeGetMap(lord);
        var snapshot = CreateLordSnapshot(lord, map, includeOwnedPawns: false);
        coordinator.HandleRaidLordDestroyed(snapshot, () => AutoCaptureDownedEnemiesAfterRaid(map, lord?.faction));
    }

    private RaidLordSnapshot? CreateLordSnapshot(Lord? lord, bool includeOwnedPawns)
    {
        return CreateLordSnapshot(lord, SafeGetMap(lord), includeOwnedPawns);
    }

    private RaidLordSnapshot? CreateLordSnapshot(Lord? lord, Map? map, bool includeOwnedPawns)
    {
        if (lord == null)
        {
            return null;
        }

        var job = lord.LordJob;
        var isKnownRaidJob = job is LordJob_AssaultColony ||
                             job is LordJob_Siege ||
                             job is LordJob_StageThenAttack ||
                             job is LordJob_SleepThenAssaultColony ||
                             job is LordJob_BossgroupAssaultColony;

        IReadOnlyList<RaidPawnSnapshot>? ownedPawns = null;
        if (includeOwnedPawns && lord.ownedPawns != null)
        {
            var rawPawns = lord.ownedPawns;
            var snapshots = new List<RaidPawnSnapshot>(rawPawns.Count);
            for (var i = 0; i < rawPawns.Count; i++)
            {
                var pawn = rawPawns[i];
                if (pawn != null)
                {
                    snapshots.Add(new RaidPawnSnapshot(pawn.Spawned, pawn.Downed, pawn.Dead));
                }
            }

            ownedPawns = snapshots;
        }

        return new RaidLordSnapshot(
            HasMap: map != null,
            HasFaction: lord.faction != null,
            IsHostileToPlayer: lord.faction != null && isHostileToPlayerPredicate(lord.faction),
            LordJobTypeName: job?.GetType().Name,
            OwnedPawns: ownedPawns,
            IsKnownRaidJobType: isKnownRaidJob);
    }

    private static void NotifyAutoCapturedEnemies(int designatedCount)
    {
        try
        {
            Messages.Message(
                "CaptureThem_AutoCapturedEnemiesMessage".Translate(designatedCount),
                MessageTypeDefOf.NeutralEvent,
                historical: false);
        }
        catch
        {
            // Silently ignore if message queue or DefOf is uninitialized in isolated environments
        }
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
            var playerFaction = Find.FactionManager?.OfPlayer;
            if (playerFaction == null)
            {
                var relation = faction.RelationWith(Faction.OfPlayerSilentFail, false);
                return relation?.kind == FactionRelationKind.Hostile;
            }

            return faction.HostileTo(playerFaction);
        }
        catch
        {
            try
            {
                var rel = faction.RelationKindWith(Faction.OfPlayerSilentFail);
                return rel == FactionRelationKind.Hostile;
            }
            catch
            {
                return false;
            }
        }
    }
}
