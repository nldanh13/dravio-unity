using System;
using System.Collections.Generic;

namespace Dravio.Domain.Core
{
    /// <summary>
    /// Mã lỗi có kiểu của command bus (src/engine/core/errors.ts). Giữ đủ 30 mã của bản TS (khóa i18n
    /// <c>commandError.&lt;code&gt;</c> không đổi), cộng 18 mã mới của U2.5 (gói thường, tổ ấp, từ chối lai) 10 mã của U2.7 (kho, nâng cấp, trang trí) 9 mã của U2.8 (đường đi, thám hiểm, mở thế giới) và 15 mã của U2.6 (sức khỏe, chăm sóc, thiên tai). U2.1 phát các mã của feed/consumeFood/pet/rename/advanceTime;
    /// U2.3 thêm moveDragon/setProductionSlot/unlockHabitat/surveyHabitat/viewBiologyProfile; U2.4 thêm gói Starter và hướng dẫn.
    /// </summary>
    public enum DomainErrorCode
    {
        [WireName("invalid-command")] InvalidCommand,
        [WireName("unknown-dragon")] UnknownDragon,
        [WireName("dragon-unavailable")] DragonUnavailable,
        [WireName("zone-locked")] ZoneLocked,
        [WireName("habitat-locked")] HabitatLocked,
        [WireName("food-too-fast")] FoodTooFast,
        [WireName("food-limit")] FoodLimit,
        [WireName("unknown-food")] UnknownFood,
        [WireName("food-expired")] FoodExpired,
        [WireName("wrong-diet")] WrongDiet,
        [WireName("wrong-place")] WrongPlace,
        [WireName("feed-cooldown")] FeedCooldown,
        [WireName("pet-cooldown")] PetCooldown,
        [WireName("name-empty")] NameEmpty,
        [WireName("name-too-long")] NameTooLong,
        [WireName("name-invalid-chars")] NameInvalidChars,
        // Mã của world/habitat (U2.3) và của gói trứng/hướng dẫn (U2.4).
        [WireName("zone-full")] ZoneFull,
        [WireName("habitat-unsuitable")] HabitatUnsuitable,
        [WireName("already-there")] AlreadyThere,
        [WireName("not-placed")] NotPlaced,
        [WireName("production-budget-full")] ProductionBudgetFull,
        [WireName("unknown-habitat")] UnknownHabitat,
        [WireName("habitat-already-unlocked")] HabitatAlreadyUnlocked,
        [WireName("unlock-requirement-missing")] UnlockRequirementMissing,
        [WireName("discovery-already-known")] DiscoveryAlreadyKnown,
        [WireName("survey-requirement-missing")] SurveyRequirementMissing,
        [WireName("tutorial-pack-used")] TutorialPackUsed,
        [WireName("pack-pending")] PackPending,
        [WireName("no-pending-pack")] NoPendingPack,
        [WireName("not-enough-gold")] NotEnoughGold,
        // ---- U2.5: implementation mới (không có ở TS b33ec7a, không thuộc 30 mã có parity) ----
        [WireName("unknown-pack")] UnknownPack,
        [WireName("storage-full")] StorageFull,
        [WireName("nest-busy")] NestBusy,
        [WireName("no-egg")] NoEgg,
        [WireName("egg-not-ready")] EggNotReady,
        [WireName("egg-ready")] EggReady,
        [WireName("tap-too-fast")] TapTooFast,
        [WireName("tap-limit")] TapLimit,
        // Từ chối cặp lai: một mã cho mỗi BreedRejection của checkBreed (TS), tiền tố "breed-".
        [WireName("breed-same-dragon")] BreedSameDragon,
        [WireName("breed-invalid-genotype")] BreedInvalidGenotype,
        [WireName("breed-released")] BreedReleased,
        [WireName("breed-emergency-shelter")] BreedEmergencyShelter,
        [WireName("breed-not-adult")] BreedNotAdult,
        [WireName("breed-busy")] BreedBusy,
        [WireName("breed-cooldown")] BreedCooldown,
        [WireName("breed-different-group")] BreedDifferentGroup,
        [WireName("breed-related")] BreedRelated,
        [WireName("breed-no-candidates")] BreedNoCandidates,
        // ---- U2.7: quản lý khu bảo tồn (implementation mới) ----
        [WireName("dragon-locked")] DragonLocked,
        [WireName("dragon-busy")] DragonBusy,
        [WireName("last-dragon")] LastDragon,
        [WireName("nothing-to-sell")] NothingToSell,
        [WireName("quote-changed")] QuoteChanged,
        [WireName("unknown-upgrade")] UnknownUpgrade,
        [WireName("upgrade-maxed")] UpgradeMaxed,
        [WireName("unknown-decoration")] UnknownDecoration,
        [WireName("decoration-owned")] DecorationOwned,
        [WireName("decoration-not-owned")] DecorationNotOwned,
        // ---- U2.8: thế giới và thám hiểm (implementation mới) ----
        [WireName("no-route")] NoRoute,
        [WireName("unknown-route")] UnknownRoute,
        [WireName("route-locked")] RouteLocked,
        [WireName("expedition-busy")] ExpeditionBusy,
        [WireName("dragon-unsuited")] DragonUnsuited,
        [WireName("no-expedition")] NoExpedition,
        [WireName("expedition-not-ready")] ExpeditionNotReady,
        [WireName("route-rewards-undefined")] RouteRewardsUndefined,
        [WireName("unknown-zone")] UnknownZone,
        // ---- U2.6: sức khỏe, chăm sóc, thiên tai (implementation mới) ----
        [WireName("vitals-below-threshold")] VitalsBelowThreshold,
        [WireName("breed-vitals-below-threshold")] BreedVitalsBelowThreshold,
        [WireName("unknown-case")] UnknownCase,
        [WireName("case-already-assessed")] CaseAlreadyAssessed,
        [WireName("case-not-assessed")] CaseNotAssessed,
        [WireName("case-queued")] CaseQueued,
        [WireName("care-already-started")] CareAlreadyStarted,
        [WireName("care-not-started")] CareNotStarted,
        [WireName("care-not-complete")] CareNotComplete,
        [WireName("case-already-reviewed")] CaseAlreadyReviewed,
        [WireName("case-not-reviewed")] CaseNotReviewed,
        [WireName("unknown-care-plan")] UnknownCarePlan,
        [WireName("care-plan-wrong-site")] CarePlanWrongSite,
        [WireName("care-plan-unsuitable")] CarePlanUnsuitable,
        [WireName("no-disaster-warning")] NoDisasterWarning,
        // ---- U2.10: kinh tế và nghiên cứu (ADR 0204, đã duyệt E1, E2, E5, R11) ----
        [WireName("pack-daily-limit")] PackDailyLimit,
        [WireName("projects-maxed")] ProjectsMaxed,
        [WireName("not-enough-materials")] NotEnoughMaterials,
        [WireName("not-observable")] NotObservable,
        [WireName("observation-cooldown")] ObservationCooldown,
        // ---- U2.11: nhiệm vụ (ADR 0206) ----
        [WireName("unknown-quest")] UnknownQuest,
        [WireName("quest-locked")] QuestLocked,
        [WireName("quest-not-ready")] QuestNotReady,
        [WireName("quest-completed")] QuestAlreadyCompleted,
        // ---- U7.1: thi đấu giao hữu theo lượt (PvE) ----
        [WireName("unknown-battle-stage")] UnknownBattleStage,
        [WireName("battle-stage-locked")] BattleStageLocked,
        [WireName("battle-team-invalid")] BattleTeamInvalid,
        [WireName("battle-replay-invalid")] BattleReplayInvalid,
        [WireName("battle-not-won")] BattleNotWon,
        // ---- U8.1: cấp người chơi, nhiệm vụ, bậc habitat ----
        [WireName("unknown-achievement")] UnknownAchievement,
        [WireName("achievement-maxed")] AchievementMaxed,
        [WireName("achievement-not-ready")] AchievementNotReady,
        [WireName("unknown-milestone")] UnknownMilestone,
        [WireName("milestone-claimed")] MilestoneClaimed,
        [WireName("milestone-locked")] MilestoneLocked,
        [WireName("milestone-not-ready")] MilestoneNotReady,
        [WireName("unknown-daily-task")] UnknownDailyTask,
        [WireName("daily-task-claimed")] DailyTaskClaimed,
        [WireName("daily-task-not-ready")] DailyTaskNotReady,
        [WireName("habitat-tier-maxed")] HabitatTierMaxed,
        [WireName("player-level-too-low")] PlayerLevelTooLow,
        // U8.3: named greenhouse research
        [WireName("unknown-research")] UnknownResearch,
        [WireName("research-done")] ResearchDone,
        [WireName("research-locked")] ResearchLocked,
        // Cozy extras: island props and focus sessions
        [WireName("unknown-island-prop")] UnknownIslandProp,
        [WireName("island-prop-locked")] IslandPropLocked,
        [WireName("island-prop-bad-position")] IslandPropBadPosition,
        [WireName("island-prop-cell-taken")] IslandPropCellTaken,
        [WireName("island-prop-limit")] IslandPropLimit,
        [WireName("island-prop-missing")] IslandPropMissing,
        [WireName("focus-running")] FocusRunning,
        [WireName("focus-not-running")] FocusNotRunning,
        [WireName("focus-not-finished")] FocusNotFinished,
        // Cloud-veil gates
        [WireName("veil-gate-cleared")] VeilGateCleared,
    }

    /// <summary>Lỗi nghiệp vụ trả về từ dispatch. Không phải exception: lệnh bị từ chối là luồng bình thường.</summary>
    public sealed class DomainError
    {
        public DomainError(DomainErrorCode code, string detail = null)
        {
            Code = code;
            Detail = detail;
        }

        public DomainErrorCode Code { get; }

        /// <summary>Mã dạng chuỗi giống TypeScript, ví dụ "pet-cooldown".</summary>
        public string WireCode => Code.ToWire();

        /// <summary>Khóa i18n để UI hiển thị: <c>commandError.&lt;code&gt;</c>.</summary>
        public string MessageKey => "commandError." + WireCode;

        public string Detail { get; }

        public override string ToString() => Detail == null ? WireCode : WireCode + ": " + Detail;
    }

    /// <summary>
    /// Vi phạm bất biến domain (dữ liệu hỏng, ID catalog không tồn tại, tràn số tiền).
    /// Khác <see cref="DomainError"/>: đây là lỗi lập trình hoặc save hỏng, không phải lệnh bị từ chối.
    /// </summary>
    public sealed class DomainInvariantException : Exception
    {
        public DomainInvariantException(string message) : base(message) { }
    }

    /// <summary>Kết quả kiểm tra GameState: danh sách lỗi dạng "path: lý do" giống validateGameState của TS.</summary>
    public sealed class ValidationResult
    {
        public ValidationResult(IReadOnlyList<string> errors) { Errors = errors ?? Array.Empty<string>(); }
        public IReadOnlyList<string> Errors { get; }
        public bool IsValid => Errors.Count == 0;
        public override string ToString() => IsValid ? "valid" : string.Join("; ", Errors);
    }
}
