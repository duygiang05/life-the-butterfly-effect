using System;
using System.Collections.Generic;
using System.Globalization;
using Life.Domain.Commands;
using Life.Domain.Economy;
using Life.Domain.Events;
using Life.Domain.Model;

namespace Life.Domain.Simulation
{
    public interface ILifeSimulation
    {
        DomainResult Apply(GameState state, GameCommand command, GameCatalog catalog);
    }

    /// <summary>
    /// Pure C# authoritative offline simulation engine for LIFE — The Butterfly Effect.
    /// Zero UnityEngine dependency. Copy-on-write state transitions ensure failed commands never mutate live state.
    /// </summary>
    public sealed class LifeSimulationEngine : ILifeSimulation
    {
        private const int MaxEffectsPerCommand = 64;

        public DomainResult Apply(GameState state, GameCommand command, GameCatalog catalog)
        {
            if (command == null || string.IsNullOrEmpty(command.Type) || string.IsNullOrEmpty(command.CommandId))
            {
                return DomainResult.Fail(ErrorCodes.InvalidCommand, "Lệnh không hợp lệ hoặc thiếu CommandId.", false, state != null ? state.Revision : 0);
            }
            if (catalog == null)
            {
                return DomainResult.Fail(ErrorCodes.InvariantViolation, "Catalog chưa được tải.", false, state != null ? state.Revision : 0);
            }
            if (!string.IsNullOrEmpty(command.RulesetVersion) &&
                !string.Equals(command.RulesetVersion, GameState.CurrentRulesetVersion, StringComparison.Ordinal))
            {
                return DomainResult.Fail(ErrorCodes.RulesetMismatch, "Phiên bản luật chơi không khớp.", false, state != null ? state.Revision : 0);
            }

            if (string.Equals(command.Type, CommandTypes.CreateLife, StringComparison.Ordinal))
            {
                return HandleCreateLife(command, catalog);
            }

            if (state == null)
            {
                return DomainResult.Fail(ErrorCodes.NotFound, "Không tìm thấy dữ liệu cuộc đời hiện tại.", false, 0);
            }

            if (command.ExpectedRevision != state.Revision)
            {
                return DomainResult.Fail(
                    ErrorCodes.StaleRevision,
                    "Phiên bản dữ liệu đã thay đổi (kỳ vọng " + command.ExpectedRevision + ", hiện tại " + state.Revision + ").",
                    true,
                    state.Revision);
            }

            if (state.IsLifeCompleted && !string.Equals(command.Type, CommandTypes.CreateBranch, StringComparison.Ordinal))
            {
                return DomainResult.Fail(ErrorCodes.LifeCompleted, "Cuộc đời này đã hoàn thành mốc tổng kết.", false, state.Revision);
            }

            // Copy-on-write candidate state
            GameState next = state.Clone();

            switch (command.Type)
            {
                case CommandTypes.PerformActivity:
                    return HandlePerformActivity(next, command, catalog);
                case CommandTypes.AdvanceQuarter:
                    return HandleAdvanceQuarter(next, command, catalog);
                case CommandTypes.ResolveEvent:
                    return HandleResolveEvent(next, command, catalog);
                case CommandTypes.PurchaseItem:
                    return HandlePurchaseItem(next, command);
                case CommandTypes.SetGoal:
                    return HandleSetGoal(next, command);
                case CommandTypes.ApplyForJob:
                    return HandleApplyForJob(next, command);
                case CommandTypes.ChooseEducation:
                    return HandleChooseEducation(next, command);
                case CommandTypes.CreateBranch:
                    return HandleCreateBranch(next, command);
                case CommandTypes.StartProject:
                    return HandleStartProject(next, command);
                case CommandTypes.WorkOnProject:
                    return HandleWorkOnProject(next, command);
                default:
                    return DomainResult.Fail(ErrorCodes.InvalidCommand, "Loại lệnh không được hỗ trợ: " + command.Type, false, state.Revision);
            }
        }

        private DomainResult HandleCreateLife(GameCommand command, GameCatalog catalog)
        {
            string playerName = command.GetPayload("playerName", "Minh An").Trim();
            if (string.IsNullOrEmpty(playerName)) playerName = "Minh An";
            if (playerName.Length > 32) playerName = playerName.Substring(0, 32);

            string pronoun = command.GetPayload("pronoun", "bạn");
            string background = command.GetPayload("background", "neighborhood_balanced");
            string difficulty = command.GetPayload("difficulty", "standard");
            string seedText = command.GetPayload("seed", string.Empty);

            ulong seed;
            if (!ulong.TryParse(seedText, NumberStyles.Integer, CultureInfo.InvariantCulture, out seed) || seed == 0UL)
            {
                seed = StableHash.Fnv1a64((command.SaveId ?? "save") + ":" + playerName + ":" + command.CommandId);
                if (seed == 0UL) seed = 1337UL;
            }

            int startAgeYears = ParseInt(command.GetPayload("startAgeYears", "6"), AgeHelper.StartAgeYears);
            if (startAgeYears < 6) startAgeYears = 6;
            if (startAgeYears > 18) startAgeYears = 18;

            GameState next = new GameState();
            next.SaveId = string.IsNullOrEmpty(command.SaveId) ? "slot-1" : command.SaveId;
            next.DisplayName = playerName + " — Cuộc đời mới";
            next.Mode = "solo";
            next.SchemaVersion = GameState.CurrentSchemaVersion;
            next.RulesetVersion = GameState.CurrentRulesetVersion;
            next.CatalogVersion = catalog.CatalogVersion;
            next.RngVersion = Pcg32Rng.AlgorithmVersion;
            next.Seed = seed;
            next.Revision = 1;
            next.RngStreams = DeterministicRngSet.CreateFromSeed(seed);

            Pcg32Rng cosmeticRng = next.RngStreams.OpenCosmetic();
            Pcg32Rng worldRng = next.RngStreams.OpenWorld();

            PlayerState p = next.Player;
            p.Id = "player";
            p.Name = playerName;
            p.Pronoun = pronoun;
            p.Background = background;
            p.DifficultyMode = difficulty;
            p.AgeQuarters = startAgeYears * AgeHelper.QuartersPerYear;
            p.ApMax = AgeHelper.GetDefaultApMax(p.AgeQuarters);
            p.ApCurrent = p.ApMax;
            p.EducationStatus = startAgeYears < 12 ? "elementary" : (startAgeYears < 18 ? "secondary" : "graduate");
            p.CareerId = "none";
            p.CareerLevel = 0;
            p.QuarterIncomeVnd = 0;
            p.CurrentGoal = "Khám phá khu phố và kết bạn mới";
            p.Appearance.BaseIndex = ParseInt(command.GetPayload("baseIndex", "0"), 0);
            p.Appearance.HairIndex = ParseInt(command.GetPayload("hairIndex", "0"), 0);
            p.Appearance.OutfitIndex = ParseInt(command.GetPayload("outfitIndex", "0"), 0);
            p.Appearance.AccessoryIndex = ParseInt(command.GetPayload("accessoryIndex", "0"), 0);

            // Seeded balanced starting stats (no gender/appearance scoring)
            p.SetStatClamped(StatNames.Health, 75 + cosmeticRng.NextInt(0, 11));
            p.SetStatClamped(StatNames.Mood, 70 + cosmeticRng.NextInt(0, 11));
            p.SetStatClamped(StatNames.Energy, 85);
            p.SetStatClamped(StatNames.Knowledge, 30 + cosmeticRng.NextInt(0, 15));
            p.SetStatClamped(StatNames.CareerSkill, 10 + cosmeticRng.NextInt(0, 10));
            p.SetStatClamped(StatNames.Creativity, 28 + cosmeticRng.NextInt(0, 16));
            p.SetStatClamped(StatNames.Social, 32 + cosmeticRng.NextInt(0, 15));
            p.SetStatClamped(StatNames.Reputation, 25);
            p.SetStatClamped(StatNames.Belonging, 45);
            p.SetStatClamped(StatNames.Curiosity, 45 + cosmeticRng.NextInt(0, 20));
            p.SetStatClamped(StatNames.Persistence, 45 + cosmeticRng.NextInt(0, 20));
            p.SetStatClamped(StatNames.Openness, 45 + cosmeticRng.NextInt(0, 20));
            p.SetStatClamped(StatNames.Caution, 40 + cosmeticRng.NextInt(0, 20));

            long startingAllowance = string.Equals(background, "rural_cozy", StringComparison.Ordinal) ? 200000L : 300000L;
            ApplyMoneyDelta(next, command.CommandId, startingAllowance, "Quỹ tiết kiệm ban đầu của gia đình", "family");

            // Initialize WorldState
            next.World.StartYear = 2030;
            next.World.CurrentTick = 0;
            next.World.RegionName = string.Equals(background, "rural_cozy", StringComparison.Ordinal) ? "Thị trấn Đồng Xanh" : "Phường Nắng Mới";
            next.World.CostIndex = 100;
            next.World.MarketDemand["technology"] = 95 + worldRng.NextInt(0, 16);
            next.World.MarketDemand["education"] = 95 + worldRng.NextInt(0, 16);
            next.World.MarketDemand["creative"] = 95 + worldRng.NextInt(0, 16);
            next.World.MarketDemand["community"] = 100;
            next.World.ActiveTrendSummary = "Khu phố yên bình, các lớp kỹ năng cộng đồng bắt đầu mở cửa.";

            // Persist RNG streams after init
            next.RngStreams.Cosmetic = cosmeticRng.CaptureState();
            next.RngStreams.World = worldRng.CaptureState();

            // Initialize NPCs from catalog in deterministic order
            List<NpcBlueprint> blueprints = new List<NpcBlueprint>(catalog.Npcs);
            blueprints.Sort(delegate(NpcBlueprint a, NpcBlueprint b) { return string.CompareOrdinal(a.Id, b.Id); });

            int ageOffset = startAgeYears - AgeHelper.StartAgeYears;
            for (int i = 0; i < blueprints.Count; i++)
            {
                NpcBlueprint bp = blueprints[i];
                NpcState npc = new NpcState();
                npc.Id = bp.Id;
                npc.Name = bp.Name;
                npc.Role = bp.Role;
                npc.AgeQuarters = (bp.InitialAgeYears + ageOffset) * AgeHelper.QuartersPerYear;
                npc.HomeLocationId = bp.HomeLocationId;
                npc.CurrentLocationId = bp.HomeLocationId;
                npc.Occupation = bp.Occupation;
                npc.CurrentGoal = bp.InitialGoal;
                npc.Knowledge = bp.Knowledge;
                npc.CareerSkill = bp.CareerSkill;
                npc.Social = bp.Social;
                npc.Energy = 80;
                npc.Curiosity = bp.Curiosity;
                npc.Persistence = bp.Persistence;
                npc.LastActionSummary = bp.Name + " đang sinh sống tại " + next.World.RegionName + ".";
                npc.LastUpdatedTick = 0;
                npc.IsActive = true;
                npc.Appearance.BaseIndex = bp.BaseIndex;
                npc.Appearance.HairIndex = bp.HairIndex;
                npc.Appearance.OutfitIndex = bp.OutfitIndex;
                next.Npcs.Add(npc);

                // Directed relationships both ways
                next.Relationships.Add(new RelationshipEdge
                {
                    SourceId = p.Id,
                    TargetId = npc.Id,
                    RelationshipType = bp.RelationshipType,
                    Closeness = bp.InitialCloseness,
                    Trust = bp.InitialTrust,
                    LastInteractionTick = 0
                });
                next.Relationships.Add(new RelationshipEdge
                {
                    SourceId = npc.Id,
                    TargetId = p.Id,
                    RelationshipType = bp.RelationshipType,
                    Closeness = bp.InitialCloseness,
                    Trust = bp.InitialTrust,
                    LastInteractionTick = 0
                });
            }

            next.Presentation.LocationId = "neighborhood";
            next.Presentation.SpawnId = "home_door";
            next.Presentation.GridX = 8;
            next.Presentation.GridY = 20;

            AddJournal(
                next,
                "milestone",
                "Khởi đầu hành trình",
                p.Name + " bắt đầu cuộc sống tại " + next.World.RegionName + " ở tuổi " + p.AgeYears + " (Q1/" + next.World.CalendarYear + ").",
                null,
                null);

            List<string> summaries = new List<string>
            {
                "Tạo cuộc đời mới cho " + p.Name + " (Seed " + seed + ")."
            };
            return DomainResult.Ok(next, summaries);
        }

        private DomainResult HandlePerformActivity(GameState next, GameCommand command, GameCatalog catalog)
        {
            EventOccurrence pending = next.GetPendingOccurrence();
            if (pending != null && pending.IsMandatory)
            {
                return DomainResult.Fail(ErrorCodes.PendingEventRequired, "Cần xử lý sự kiện đang chờ trước khi thực hiện hoạt động mới.", false, next.Revision);
            }

            string activityId = command.GetPayload("activityId", string.Empty);
            ActivityTemplate act = catalog.FindActivity(activityId);
            if (act == null)
            {
                return DomainResult.Fail(ErrorCodes.NotFound, "Không tìm thấy hoạt động: " + activityId, false, next.Revision);
            }

            if (next.Player.AgeYears < act.MinAge || next.Player.AgeYears > act.MaxAge)
            {
                return DomainResult.Fail(
                    ErrorCodes.ConditionNotMet,
                    "Hoạt động '" + act.Label + "' yêu cầu độ tuổi từ " + act.MinAge + " đến " + act.MaxAge + ".",
                    false,
                    next.Revision);
            }

            if (next.Player.ApCurrent < act.ApCost)
            {
                return DomainResult.Fail(
                    ErrorCodes.InsufficientAp,
                    "Không đủ AP (cần " + act.ApCost + " AP, hiện còn " + next.Player.ApCurrent + " AP).",
                    false,
                    next.Revision);
            }

            if (next.Player.CashVnd < act.CashCostVnd)
            {
                return DomainResult.Fail(
                    ErrorCodes.InsufficientFunds,
                    "Không đủ tiền ảo (cần " + act.CashCostVnd.ToString("N0", CultureInfo.InvariantCulture) + " VND).",
                    false,
                    next.Revision);
            }

            Dictionary<string, string> bindings = new Dictionary<string, string>(StringComparer.Ordinal);
            if (!string.IsNullOrEmpty(act.TargetNpcId))
            {
                bindings["target"] = act.TargetNpcId;
            }

            if (!ConditionEvaluator.Evaluate(next, act.Conditions, bindings))
            {
                return DomainResult.Fail(ErrorCodes.ConditionNotMet, "Chưa đủ điều kiện để thực hiện '" + act.Label + "'.", false, next.Revision);
            }

            next.Player.ApCurrent -= act.ApCost;
            List<string> summaries = new List<string>();
            if (act.CashCostVnd > 0)
            {
                ApplyMoneyDelta(next, command.CommandId, -act.CashCostVnd, "Chi phí hoạt động: " + act.Label, next.Player.Id);
                summaries.Add("-" + act.CashCostVnd.ToString("N0", CultureInfo.InvariantCulture) + " VND");
            }

            int effectCounter = 0;
            for (int i = 0; i < act.Effects.Count; i++)
            {
                ApplyEffect(next, command.CommandId, act.Effects[i], bindings, null, summaries, ref effectCounter);
            }

            AddJournal(
                next,
                "activity",
                act.Label,
                act.Description + (summaries.Count > 0 ? " (" + string.Join(", ", summaries.ToArray()) + ")" : string.Empty),
                null,
                null);

            AchievementCatalog.EvaluateAll(next, summaries);
            next.Revision++;
            return DomainResult.Ok(next, summaries);
        }

        private DomainResult HandleAdvanceQuarter(GameState next, GameCommand command, GameCatalog catalog)
        {
            EventOccurrence pending = next.GetPendingOccurrence();
            if (pending != null && pending.IsMandatory)
            {
                return DomainResult.Fail(ErrorCodes.PendingEventRequired, "Cần giải quyết sự kiện đang chờ trước khi tiến quý.", false, next.Revision);
            }

            List<string> summaries = new List<string>();
            Pcg32Rng worldRng = next.RngStreams.OpenWorld();
            Pcg32Rng npcRng = next.RngStreams.OpenNpc();
            Pcg32Rng eventRng = next.RngStreams.OpenEvent();

            // 1. Advance integer quarter & age
            next.World.CurrentTick++;
            next.Player.AgeQuarters++;
            next.Player.ApMax = AgeHelper.GetDefaultApMax(next.Player.AgeQuarters);
            next.Player.ApCurrent = next.Player.ApMax;

            LifeStage newStage = AgeHelper.GetStage(next.Player.AgeQuarters);
            LifeStage prevStage = AgeHelper.GetStage(next.Player.AgeQuarters - 1);
            if (newStage != prevStage)
            {
                string stageMsg = "Bước sang giai đoạn " + AgeHelper.GetStageLabelVi(newStage) + " ở tuổi " + next.Player.AgeYears + ".";
                AddJournal(next, "milestone", "Chuyển giai đoạn cuộc đời", stageMsg, null, null);
                summaries.Add(stageMsg);
            }

            // 2. Apply due scheduled effects in deterministic (DueTick, EffectId) order
            List<ScheduledEffect> dueList = new List<ScheduledEffect>();
            for (int i = 0; i < next.ScheduledEffects.Count; i++)
            {
                ScheduledEffect se = next.ScheduledEffects[i];
                if (string.Equals(se.Status, "pending", StringComparison.Ordinal) && se.DueTick <= next.World.CurrentTick)
                {
                    dueList.Add(se);
                }
            }
            dueList.Sort(delegate(ScheduledEffect a, ScheduledEffect b)
            {
                int cmp = a.DueTick.CompareTo(b.DueTick);
                return cmp != 0 ? cmp : string.CompareOrdinal(a.EffectId, b.EffectId);
            });

            List<string> triggeredCauseIds = new List<string>();
            int effectCounter = 0;
            for (int i = 0; i < dueList.Count; i++)
            {
                ScheduledEffect se = dueList[i];
                if (se.ExpiresTick > 0 && next.World.CurrentTick > se.ExpiresTick)
                {
                    se.Status = "expired";
                    se.SkipReason = "Hết hạn vào quý " + next.World.CurrentTick;
                    continue;
                }

                if (!CheckScheduledCondition(next, se))
                {
                    se.Status = "skipped";
                    se.SkipReason = "Điều kiện bối cảnh không còn phù hợp.";
                    continue;
                }

                ApplyScheduledEffectPayload(next, command.CommandId, se, summaries, ref effectCounter);
                se.Status = "applied";
                if (!string.IsNullOrEmpty(se.SourceOccurrenceId) && !triggeredCauseIds.Contains(se.SourceOccurrenceId))
                {
                    triggeredCauseIds.Add(se.SourceOccurrenceId);
                }
            }

            // 3. Update macro world trends (GDD Section 4.6 formula)
            UpdateWorldMarket(next.World, worldRng);

            // 4. Simulate Living NPCs independently of scene
            LivingNpcSimulator.SimulateQuarter(next, npcRng);

            // 5. Apply quarterly support/salary & essential expenses through ledger
            ApplyQuarterlyFinances(next, command.CommandId, summaries);

            // Natural slight energy recovery at start of new quarter
            next.Player.SetStatClamped(StatNames.Energy, next.Player.GetStat(StatNames.Energy) + 12);

            // 6. Check summary milestone (age 80)
            if (next.Player.AgeQuarters >= AgeHelper.SummaryAgeQuarters)
            {
                next.IsLifeCompleted = true;
                AddJournal(
                    next,
                    "milestone",
                    "Tổng kết cuộc đời",
                    next.Player.Name + " đã đi qua hành trình đến tuổi " + next.Player.AgeYears + " với nhiều ký ức và đóng góp đáng nhớ.",
                    null,
                    null);
                summaries.Add("Hoàn thành mốc tổng kết cuộc đời ở tuổi 80.");
            }
            else
            {
                // 7. Select up to 1 main event occurrence for this quarter
                EventOccurrence created = SelectAndCreateQuarterEvent(next, catalog, eventRng, triggeredCauseIds);
                if (created != null)
                {
                    summaries.Add("Sự kiện mới: " + created.Title);
                }
                else
                {
                    AddJournal(
                        next,
                        "quiet",
                        "Một quý yên bình",
                        "Quý " + next.World.QuarterOfYear + "/" + next.World.CalendarYear + " trôi qua nhẹ nhàng tại " + next.World.RegionName + ".",
                        null,
                        null);
                    summaries.Add("Một quý yên bình tại " + next.World.RegionName + ".");
                }
            }

            AchievementCatalog.EvaluateAll(next, summaries);
            next.RngStreams.World = worldRng.CaptureState();
            next.RngStreams.Npc = npcRng.CaptureState();
            next.RngStreams.Event = eventRng.CaptureState();
            next.Revision++;

            return DomainResult.Ok(next, summaries);
        }

        private DomainResult HandleResolveEvent(GameState next, GameCommand command, GameCatalog catalog)
        {
            string occurrenceId = command.GetPayload("occurrenceId", string.Empty);
            string choiceId = command.GetPayload("choiceId", string.Empty);

            EventOccurrence occ = null;
            for (int i = 0; i < next.Occurrences.Count; i++)
            {
                if (string.Equals(next.Occurrences[i].OccurrenceId, occurrenceId, StringComparison.Ordinal))
                {
                    occ = next.Occurrences[i];
                    break;
                }
            }

            if (occ == null)
            {
                return DomainResult.Fail(ErrorCodes.NotFound, "Không tìm thấy sự kiện: " + occurrenceId, false, next.Revision);
            }
            if (!occ.IsPending)
            {
                return DomainResult.Fail(ErrorCodes.InvalidCommand, "Sự kiện này đã được giải quyết trước đó.", false, next.Revision);
            }

            EventTemplate template = catalog.FindEvent(occ.TemplateId);
            if (template == null)
            {
                return DomainResult.Fail(ErrorCodes.NotFound, "Không tìm thấy template sự kiện: " + occ.TemplateId, false, next.Revision);
            }

            EventChoiceDefinition choice = null;
            for (int i = 0; i < template.Choices.Count; i++)
            {
                if (string.Equals(template.Choices[i].Id, choiceId, StringComparison.Ordinal))
                {
                    choice = template.Choices[i];
                    break;
                }
            }

            if (choice == null)
            {
                return DomainResult.Fail(ErrorCodes.InvalidChoice, "Lựa chọn không hợp lệ: " + choiceId, false, next.Revision);
            }

            if (choice.Requires != null && !ConditionEvaluator.Evaluate(next, choice.Requires, occ.ActorBindings))
            {
                return DomainResult.Fail(
                    ErrorCodes.ConditionNotMet,
                    string.IsNullOrEmpty(choice.UnavailableReason) ? "Không đủ điều kiện cho lựa chọn này." : choice.UnavailableReason,
                    false,
                    next.Revision);
            }

            List<string> summaries = new List<string>();
            int effectCounter = 0;
            for (int i = 0; i < choice.Effects.Count; i++)
            {
                ApplyEffect(next, command.CommandId, choice.Effects[i], occ.ActorBindings, occ.OccurrenceId, summaries, ref effectCounter);
            }

            occ.IsPending = false;
            occ.ResolvedChoiceId = choice.Id;
            occ.ResolvedChoiceLabel = ConditionEvaluator.FormatText(next, choice.Label, occ.ActorBindings);
            occ.AppliedEffectSummaries.AddRange(summaries);

            AddJournal(
                next,
                occ.Category,
                occ.Title,
                "Đã chọn: " + occ.ResolvedChoiceLabel + (summaries.Count > 0 ? " -> " + string.Join(", ", summaries.ToArray()) : string.Empty),
                occ.OccurrenceId,
                occ.CauseIds);

            AchievementCatalog.EvaluateAll(next, summaries);
            next.Revision++;
            return DomainResult.Ok(next, summaries);
        }

        private DomainResult HandlePurchaseItem(GameState next, GameCommand command)
        {
            string itemId = command.GetPayload("itemId", string.Empty);
            ShopItemDefinition def = ShopAndProjectsCatalog.FindItem(itemId);
            string itemName = def != null ? def.Name : command.GetPayload("itemName", "Vật dụng");
            long price = def != null ? def.PriceVnd : ParseLong(command.GetPayload("priceVnd", "0"), 0L);

            if (string.IsNullOrEmpty(itemId) || price <= 0)
            {
                return DomainResult.Fail(ErrorCodes.InvalidCommand, "Thông tin vật phẩm không hợp lệ.", false, next.Revision);
            }
            if (next.Player.HasFlag("owned_" + itemId))
            {
                return DomainResult.Fail(ErrorCodes.ConditionNotMet, "Bạn đã sở hữu " + itemName + " rồi.", false, next.Revision);
            }
            if (next.Player.CashVnd < price)
            {
                return DomainResult.Fail(ErrorCodes.InsufficientFunds, "Không đủ tiền ảo để mua " + itemName + ".", false, next.Revision);
            }

            ApplyMoneyDelta(next, command.CommandId, -price, "Mua vật phẩm: " + itemName, next.Player.Id);
            next.Player.AssetValueVnd = checked(next.Player.AssetValueVnd + (price / 2));
            next.Player.AddFlag("owned_" + itemId);

            List<string> summaries = new List<string>();
            summaries.Add("Đã mua " + itemName);
            if (def != null)
            {
                if (!string.IsNullOrEmpty(def.PrimaryStat) && def.PrimaryDelta != 0)
                {
                    next.Player.SetStatClamped(def.PrimaryStat, next.Player.GetStat(def.PrimaryStat) + def.PrimaryDelta);
                    summaries.Add(def.PrimaryStat + " +" + def.PrimaryDelta);
                }
                if (!string.IsNullOrEmpty(def.SecondaryStat) && def.SecondaryDelta != 0)
                {
                    next.Player.SetStatClamped(def.SecondaryStat, next.Player.GetStat(def.SecondaryStat) + def.SecondaryDelta);
                    summaries.Add(def.SecondaryStat + " +" + def.SecondaryDelta);
                }
            }

            AddJournal(next, "finance", "Mua sắm: " + itemName,
                "Đã mua " + itemName + " với giá " + price.ToString("N0", CultureInfo.InvariantCulture) + " VND (" + string.Join(", ", summaries.ToArray()) + ").",
                null, null);
            AchievementCatalog.EvaluateAll(next, summaries);
            next.Revision++;
            return DomainResult.Ok(next, summaries);
        }

        private DomainResult HandleStartProject(GameState next, GameCommand command)
        {
            string projectId = command.GetPayload("projectId", string.Empty);
            PersonalProjectDefinition def = ShopAndProjectsCatalog.FindProject(projectId);
            if (def == null)
            {
                return DomainResult.Fail(ErrorCodes.NotFound, "Không tìm thấy dự án: " + projectId, false, next.Revision);
            }
            if (next.Player.AgeYears < def.MinAge)
            {
                return DomainResult.Fail(ErrorCodes.ConditionNotMet, "Dự án '" + def.Title + "' yêu cầu từ " + def.MinAge + " tuổi.", false, next.Revision);
            }
            ProjectProgress existing = next.Player.FindProject(projectId);
            if (existing != null)
            {
                return DomainResult.Fail(ErrorCodes.ConditionNotMet, existing.IsCompleted ? "Dự án này đã hoàn thành." : "Bạn đang thực hiện dự án này rồi.", false, next.Revision);
            }
            if (next.Player.ApCurrent < def.ApPerStep)
            {
                return DomainResult.Fail(ErrorCodes.InsufficientAp, "Cần " + def.ApPerStep + " AP để khởi động dự án.", false, next.Revision);
            }
            if (next.Player.CashVnd < def.StartCostVnd)
            {
                return DomainResult.Fail(ErrorCodes.InsufficientFunds, "Cần " + def.StartCostVnd.ToString("N0", CultureInfo.InvariantCulture) + " VND vốn ban đầu.", false, next.Revision);
            }

            next.Player.ApCurrent -= def.ApPerStep;
            if (def.StartCostVnd > 0L)
            {
                ApplyMoneyDelta(next, command.CommandId, -def.StartCostVnd, "Khởi động dự án: " + def.Title, next.Player.Id);
            }

            ProjectProgress pr = new ProjectProgress
            {
                ProjectId = def.Id,
                CurrentStep = 1,
                TotalSteps = def.TotalSteps,
                StartedTick = next.World.CurrentTick,
                CompletedTick = 0,
                IsCompleted = false
            };
            next.Player.Projects.Add(pr);

            List<string> summaries = new List<string>
            {
                "Bắt đầu dự án: " + def.Title + " (1/" + def.TotalSteps + ")"
            };
            AddJournal(next, "project", "Khởi động: " + def.Title,
                "Bạn đã lên kế hoạch và thực hiện bước đầu tiên cho dự án " + def.Title + " (1/" + def.TotalSteps + ").",
                null, null);
            next.Revision++;
            return DomainResult.Ok(next, summaries);
        }

        private DomainResult HandleWorkOnProject(GameState next, GameCommand command)
        {
            string projectId = command.GetPayload("projectId", string.Empty);
            PersonalProjectDefinition def = ShopAndProjectsCatalog.FindProject(projectId);
            ProjectProgress pr = next.Player.FindProject(projectId);
            if (def == null || pr == null)
            {
                return DomainResult.Fail(ErrorCodes.NotFound, "Không tìm thấy dự án đang thực hiện: " + projectId, false, next.Revision);
            }
            if (pr.IsCompleted)
            {
                return DomainResult.Fail(ErrorCodes.ConditionNotMet, "Dự án '" + def.Title + "' đã hoàn thành rồi.", false, next.Revision);
            }
            if (next.Player.ApCurrent < def.ApPerStep)
            {
                return DomainResult.Fail(ErrorCodes.InsufficientAp, "Cần " + def.ApPerStep + " AP để tiếp tục dự án.", false, next.Revision);
            }

            next.Player.ApCurrent -= def.ApPerStep;
            pr.CurrentStep++;
            List<string> summaries = new List<string>();

            if (pr.CurrentStep >= pr.TotalSteps)
            {
                pr.CurrentStep = pr.TotalSteps;
                pr.IsCompleted = true;
                pr.CompletedTick = next.World.CurrentTick;

                if (def.RewardVnd > 0L)
                {
                    ApplyMoneyDelta(next, command.CommandId, def.RewardVnd, "Hoàn thành dự án: " + def.Title, "community");
                    summaries.Add("+" + def.RewardVnd.ToString("N0", CultureInfo.InvariantCulture) + " VND");
                }
                if (!string.IsNullOrEmpty(def.RewardStat1) && def.RewardDelta1 != 0)
                {
                    next.Player.SetStatClamped(def.RewardStat1, next.Player.GetStat(def.RewardStat1) + def.RewardDelta1);
                    summaries.Add(def.RewardStat1 + " +" + def.RewardDelta1);
                }
                if (!string.IsNullOrEmpty(def.RewardStat2) && def.RewardDelta2 != 0)
                {
                    next.Player.SetStatClamped(def.RewardStat2, next.Player.GetStat(def.RewardStat2) + def.RewardDelta2);
                    summaries.Add(def.RewardStat2 + " +" + def.RewardDelta2);
                }
                next.Player.AddFlag("completed_" + def.Id);
                if (!string.IsNullOrEmpty(def.RewardAchievementId) && !next.Player.Achievements.Contains(def.RewardAchievementId))
                {
                    next.Player.Achievements.Add(def.RewardAchievementId);
                    next.Player.Achievements.Sort(StringComparer.Ordinal);
                }
                summaries.Insert(0, "Hoàn thành dự án " + def.Title + "!");
                AddJournal(next, "milestone", "Hoàn thành dự án: " + def.Title,
                    "Sau nhiều nỗ lực, bạn đã hoàn thiện " + def.Title + " (" + string.Join(", ", summaries.ToArray()) + ").",
                    null, null);
                AchievementCatalog.EvaluateAll(next, summaries);
            }
            else
            {
                next.Player.SetStatClamped(StatNames.Persistence, next.Player.GetStat(StatNames.Persistence) + 2);
                summaries.Add("Tiến độ " + def.Title + ": " + pr.CurrentStep + "/" + pr.TotalSteps + " (Kiên trì +2)");
                AddJournal(next, "project", "Tiến triển: " + def.Title,
                    "Hoàn tất bước " + pr.CurrentStep + "/" + pr.TotalSteps + " của dự án " + def.Title + ".",
                    null, null);
            }

            next.Revision++;
            return DomainResult.Ok(next, summaries);
        }

        private DomainResult HandleSetGoal(GameState next, GameCommand command)
        {
            string goal = command.GetPayload("goal", string.Empty).Trim();
            if (string.IsNullOrEmpty(goal) || goal.Length > 100)
            {
                return DomainResult.Fail(ErrorCodes.InvalidCommand, "Mục tiêu phải dài từ 1 đến 100 ký tự.", false, next.Revision);
            }
            next.Player.CurrentGoal = goal;
            next.Revision++;
            return DomainResult.Ok(next, new List<string> { "Đặt mục tiêu mới: " + goal });
        }

        private DomainResult HandleApplyForJob(GameState next, GameCommand command)
        {
            string careerId = command.GetPayload("careerId", "technology");
            CareerTrackDefinition track = CareerEducationCatalog.FindCareer(careerId);
            if (track == null)
            {
                return DomainResult.Fail(ErrorCodes.NotFound, "Không tìm thấy nhóm nghề: " + careerId, false, next.Revision);
            }
            if (next.Player.AgeYears < track.MinAge)
            {
                return DomainResult.Fail(ErrorCodes.ConditionNotMet, "Nghề '" + track.DisplayName + "' yêu cầu tối thiểu " + track.MinAge + " tuổi.", false, next.Revision);
            }
            if (next.Player.ApCurrent < 1)
            {
                return DomainResult.Fail(ErrorCodes.InsufficientAp, "Cần 1 AP để chuẩn bị hồ sơ và phỏng vấn.", false, next.Revision);
            }

            next.Player.ApCurrent -= 1;

            int skillMatch = Math.Min(100, (next.Player.GetStat(StatNames.CareerSkill) * 100) / Math.Max(1, track.RequiredSkill));
            int knowMatch = Math.Min(100, (next.Player.GetStat(StatNames.Knowledge) * 100) / Math.Max(1, track.RequiredKnowledge));
            int expMatch = Math.Min(100, (next.Player.CareerLevel * 25) + (knowMatch / 3));
            int portfolioMatch = Math.Min(100, next.Player.GetStat(StatNames.Creativity));
            int interviewPrep = Math.Min(100, next.Player.GetStat(StatNames.Social));

            double fit = 0.40 * skillMatch + 0.25 * expMatch + 0.20 * portfolioMatch + 0.15 * interviewPrep;
            int demand;
            if (!next.World.MarketDemand.TryGetValue(track.MarketKey, out demand)) demand = 100;
            double marketMod = ((demand - 100) / 40.0) * 0.15;
            double pOffer = ClampDouble(0.10 + 0.75 * (fit / 100.0) + marketMod, 0.05, 0.95);

            Pcg32Rng eventRng = next.RngStreams.OpenEvent();
            double roll = eventRng.NextDouble();
            next.RngStreams.Event = eventRng.CaptureState();

            List<string> summaries = new List<string>();
            if (roll <= pOffer)
            {
                bool sameField = string.Equals(next.Player.CareerId, track.Id, StringComparison.Ordinal);
                next.Player.CareerId = track.Id;
                next.Player.CareerLevel = sameField ? Math.Min(5, next.Player.CareerLevel + 1) : 1;
                next.Player.QuarterIncomeVnd = checked(track.BaseQuarterSalaryVnd + ((next.Player.CareerLevel - 1) * track.LevelBonusVnd));
                string title = sameField ? "Thăng tiến sự nghiệp" : "Nhận việc mới";
                string msg = sameField
                    ? ("Bạn được thăng lên cấp " + next.Player.CareerLevel + " ngành " + track.DisplayName + " (thu nhập " + next.Player.QuarterIncomeVnd.ToString("N0", CultureInfo.InvariantCulture) + " ₫/quý).")
                    : ("Bạn đã trúng tuyển ngành " + track.DisplayName + " (thu nhập " + next.Player.QuarterIncomeVnd.ToString("N0", CultureInfo.InvariantCulture) + " ₫/quý).");
                summaries.Add(msg);
                AddJournal(next, "career", title, msg, null, null);
                if (!next.Player.Achievements.Contains("first_career"))
                {
                    next.Player.Achievements.Add("first_career");
                    next.Player.Achievements.Sort(StringComparer.Ordinal);
                }
            }
            else
            {
                next.Player.SetStatClamped(StatNames.Social, next.Player.GetStat(StatNames.Social) + 2);
                string msg = "Chưa trúng tuyển " + track.DisplayName + " (độ phù hợp " + Math.Round(fit) + "%). Hãy học thêm kỹ năng và thử lại!";
                summaries.Add(msg);
                AddJournal(next, "career", "Phỏng vấn thêm kinh nghiệm", msg, null, null);
            }

            AchievementCatalog.EvaluateAll(next, summaries);
            next.Revision++;
            return DomainResult.Ok(next, summaries);
        }

        private DomainResult HandleChooseEducation(GameState next, GameCommand command)
        {
            string pathId = command.GetPayload("educationId", string.Empty);
            EducationPathDefinition edu = CareerEducationCatalog.FindEducation(pathId);
            if (edu == null)
            {
                return DomainResult.Fail(ErrorCodes.NotFound, "Không tìm thấy chương trình học: " + pathId, false, next.Revision);
            }
            if (next.Player.AgeYears < edu.MinAge)
            {
                return DomainResult.Fail(ErrorCodes.ConditionNotMet, edu.DisplayName + " yêu cầu từ " + edu.MinAge + " tuổi trở lên.", false, next.Revision);
            }
            if (next.Player.ApCurrent < 1)
            {
                return DomainResult.Fail(ErrorCodes.InsufficientAp, "Cần 1 AP để đăng ký chương trình học.", false, next.Revision);
            }

            bool scholarship = next.Player.GetStat(StatNames.Knowledge) >= edu.MinKnowledgeForScholarship &&
                               next.Player.GetStat(StatNames.Persistence) >= 50;
            long actualFee = scholarship ? (edu.TuitionPerQuarterVnd / 4L) : edu.TuitionPerQuarterVnd;
            if (next.Player.CashVnd < actualFee)
            {
                return DomainResult.Fail(ErrorCodes.InsufficientFunds,
                    "Cần " + actualFee.ToString("N0", CultureInfo.InvariantCulture) + " ₫ học phí (gợi ý: chọn Tự học hoặc làm thêm).",
                    false, next.Revision);
            }

            next.Player.ApCurrent -= 1;
            if (actualFee > 0L)
            {
                ApplyMoneyDelta(next, command.CommandId, -actualFee, "Học phí: " + edu.DisplayName + (scholarship ? " (được học bổng 75%)" : ""), next.Player.Id);
            }

            next.Player.EducationStatus = edu.Id;
            next.Player.SetStatClamped(StatNames.Knowledge, next.Player.GetStat(StatNames.Knowledge) + 6);
            next.Player.SetStatClamped(StatNames.CareerSkill, next.Player.GetStat(StatNames.CareerSkill) + 4);
            string msg = "Đăng ký thành công: " + edu.DisplayName + (scholarship ? " kèm học bổng xuất sắc!" : ".");
            AddJournal(next, "milestone", "Định hướng giáo dục", msg, null, null);
            next.Revision++;
            return DomainResult.Ok(next, new List<string> { msg });
        }

        private DomainResult HandleCreateBranch(GameState next, GameCommand command)
        {
            string branchSaveId = command.GetPayload("branchSaveId", next.SaveId + "-branch-" + next.Revision);
            string label = command.GetPayload("branchLabel", string.Empty).Trim();
            next.ParentSaveId = next.SaveId;
            next.SaveId = branchSaveId;
            next.DisplayName = string.IsNullOrEmpty(label)
                ? (next.Player.Name + " (Nhánh tuổi " + next.Player.AgeYears + " Q" + next.World.QuarterOfYear + ")")
                : (next.Player.Name + " — " + label);
            next.Revision++;
            return DomainResult.Ok(next, new List<string> { "Đã tạo nhánh thời gian mới: " + next.DisplayName });
        }

        private void ApplyEffect(
            GameState state,
            string commandId,
            EffectDefinition eff,
            Dictionary<string, string> actorBindings,
            string sourceOccurrenceId,
            List<string> summaries,
            ref int effectCounter)
        {
            if (eff == null) return;
            effectCounter++;
            if (effectCounter > MaxEffectsPerCommand) return;

            switch (eff.Type)
            {
                case "statDelta":
                    int current = state.Player.GetStat(eff.Stat);
                    int actualDelta = eff.Delta;
                    if (eff.Delta > 0 && IsSkillStat(eff.Stat))
                    {
                        double energyFactor = 0.75 + 0.50 * (state.Player.GetStat(StatNames.Energy) / 100.0);
                        double ctxMult = ClampDouble(energyFactor, 0.5, 1.5);
                        double scaled = eff.Delta * (1.0 - 0.6 * (current / 100.0)) * ctxMult;
                        actualDelta = Math.Max(1, (int)Math.Round(scaled, MidpointRounding.AwayFromZero));
                    }
                    state.Player.SetStatClamped(eff.Stat, current + actualDelta);
                    summaries.Add(eff.Stat + (actualDelta >= 0 ? " +" : " ") + actualDelta);
                    break;

                case "moneyDelta":
                    long delta = eff.AmountVnd;
                    if (delta < 0 && state.Player.CashVnd + delta < 0)
                    {
                        delta = -state.Player.CashVnd; // Never push cash negative without explicit debt system
                    }
                    if (delta != 0)
                    {
                        string reason = string.IsNullOrEmpty(eff.Text) ? "Biến động sự kiện" : eff.Text;
                        ApplyMoneyDelta(state, commandId, delta, reason, state.Player.Id);
                        summaries.Add((delta > 0 ? "+" : "") + delta.ToString("N0", CultureInfo.InvariantCulture) + " VND");
                    }
                    break;

                case "relationshipDelta":
                    if (actorBindings != null && actorBindings.ContainsKey(eff.Target))
                    {
                        string npcId = actorBindings[eff.Target];
                        UpdateRelationship(state, state.Player.Id, npcId, eff.Field, eff.Delta);
                        UpdateRelationship(state, npcId, state.Player.Id, eff.Field, eff.Delta);
                        NpcState npc = state.FindNpc(npcId);
                        summaries.Add((npc != null ? npc.Name : npcId) + " " + eff.Field + (eff.Delta >= 0 ? " +" : " ") + eff.Delta);
                    }
                    break;

                case "addMemory":
                    string otherId = (actorBindings != null && !string.IsNullOrEmpty(eff.Target) && actorBindings.ContainsKey(eff.Target))
                        ? actorBindings[eff.Target]
                        : state.Player.Id;
                    MemoryRecord mem = new MemoryRecord
                    {
                        MemoryId = state.AllocateId("mem"),
                        ActorId = state.Player.Id,
                        OtherActorId = otherId,
                        Tick = state.World.CurrentTick,
                        Tag = eff.Tag,
                        Valence = eff.Valence == 0 ? 50 : eff.Valence,
                        Importance = eff.Importance == 0 ? 60 : eff.Importance,
                        SourceOccurrenceId = sourceOccurrenceId
                    };
                    state.Memories.Add(mem);
                    summaries.Add("Ký ức: " + eff.Tag);
                    break;

                case "addFlag":
                    state.Player.AddFlag(eff.Key);
                    summaries.Add("Đánh dấu: " + eff.Key);
                    break;

                case "scheduleEffect":
                    if (eff.NestedEffect != null)
                    {
                        ScheduledEffect se = new ScheduledEffect
                        {
                            EffectId = state.AllocateId("sch"),
                            SourceOccurrenceId = sourceOccurrenceId,
                            DueTick = state.World.CurrentTick + Math.Max(1, eff.DelayTicks),
                            ExpiresTick = eff.ExpiryTicks > 0 ? state.World.CurrentTick + eff.ExpiryTicks : 0,
                            Status = "pending",
                            EffectType = eff.NestedEffect.Type,
                            Stat = eff.NestedEffect.Stat,
                            TargetSlot = eff.NestedEffect.Target,
                            Field = eff.NestedEffect.Field,
                            Key = eff.NestedEffect.Key,
                            Text = eff.NestedEffect.Text,
                            LongValue = eff.NestedEffect.AmountVnd,
                            IntValue = eff.NestedEffect.Delta,
                            RequiredFlag = eff.RequiredFlag,
                            RequiredMemoryTag = eff.RequiredMemoryTag,
                            RequiredActorSlot = eff.NestedEffect.Target,
                            MinRelationshipTrust = eff.MinRelationshipTrust
                        };
                        if (actorBindings != null)
                        {
                            foreach (KeyValuePair<string, string> kv in actorBindings)
                            {
                                se.ActorBindings[kv.Key] = kv.Value;
                            }
                        }
                        state.ScheduledEffects.Add(se);
                        summaries.Add("Hiệu ứng cánh bướm sẽ tới sau " + eff.DelayTicks + " quý");
                    }
                    break;

                case "unlockOpportunity":
                    state.Player.Opportunities.Add(new OpportunityRecord
                    {
                        Id = eff.Key,
                        Title = string.IsNullOrEmpty(eff.Title) ? eff.Key : eff.Title,
                        Category = string.IsNullOrEmpty(eff.Category) ? "general" : eff.Category,
                        UnlockedTick = state.World.CurrentTick,
                        ExpiresTick = eff.ExpiryTicks > 0 ? state.World.CurrentTick + eff.ExpiryTicks : state.World.CurrentTick + 8,
                        SourceOccurrenceId = sourceOccurrenceId
                    });
                    summaries.Add("Mở cơ hội: " + (string.IsNullOrEmpty(eff.Title) ? eff.Key : eff.Title));
                    break;

                case "educationTransition":
                    state.Player.EducationStatus = eff.Key;
                    summaries.Add("Học vấn: " + eff.Key);
                    break;

                case "careerTransition":
                    state.Player.CareerId = eff.Key;
                    if (eff.Delta > 0) state.Player.CareerLevel += eff.Delta;
                    summaries.Add("Nghề nghiệp: " + eff.Key);
                    break;

                case "journalEntry":
                    string formatted = ConditionEvaluator.FormatText(state, eff.Text, actorBindings);
                    AddJournal(state, string.IsNullOrEmpty(eff.Category) ? "story" : eff.Category,
                        string.IsNullOrEmpty(eff.Title) ? "Ghi chép" : eff.Title, formatted, sourceOccurrenceId, null);
                    break;

                case "grantAchievement":
                    if (!state.Player.Achievements.Contains(eff.Key))
                    {
                        state.Player.Achievements.Add(eff.Key);
                        state.Player.Achievements.Sort(StringComparer.Ordinal);
                        summaries.Add("Thành tựu: " + eff.Key);
                    }
                    break;
            }
        }

        private bool CheckScheduledCondition(GameState state, ScheduledEffect se)
        {
            if (!string.IsNullOrEmpty(se.RequiredFlag) && !state.Player.HasFlag(se.RequiredFlag))
            {
                return false;
            }
            if (!string.IsNullOrEmpty(se.RequiredMemoryTag))
            {
                bool found = false;
                for (int i = 0; i < state.Memories.Count; i++)
                {
                    if (string.Equals(state.Memories[i].Tag, se.RequiredMemoryTag, StringComparison.Ordinal))
                    {
                        found = true;
                        break;
                    }
                }
                if (!found) return false;
            }
            if (se.MinRelationshipTrust > 0 && !string.IsNullOrEmpty(se.RequiredActorSlot) &&
                se.ActorBindings.ContainsKey(se.RequiredActorSlot))
            {
                RelationshipEdge edge = state.FindRelationship(state.Player.Id, se.ActorBindings[se.RequiredActorSlot]);
                if (edge == null || edge.Trust < se.MinRelationshipTrust) return false;
            }
            return true;
        }

        private void ApplyScheduledEffectPayload(
            GameState state,
            string commandId,
            ScheduledEffect se,
            List<string> summaries,
            ref int effectCounter)
        {
            EffectDefinition def = new EffectDefinition
            {
                Type = se.EffectType,
                Stat = se.Stat,
                Target = se.TargetSlot,
                Field = se.Field,
                Key = se.Key,
                Tag = se.Key,
                Text = se.Text,
                AmountVnd = se.LongValue,
                Delta = se.IntValue
            };
            ApplyEffect(state, commandId, def, se.ActorBindings, se.SourceOccurrenceId, summaries, ref effectCounter);

            List<string> causes = new List<string>();
            if (!string.IsNullOrEmpty(se.SourceOccurrenceId)) causes.Add(se.SourceOccurrenceId);
            AddJournal(
                state,
                "butterfly",
                "Hệ quả từ lựa chọn trước",
                !string.IsNullOrEmpty(se.Text) ? se.Text : ("Hiệu ứng đến hạn: " + se.EffectType + " (" + se.Key + ")"),
                se.SourceOccurrenceId,
                causes);
        }

        private EventOccurrence SelectAndCreateQuarterEvent(
            GameState state,
            GameCatalog catalog,
            Pcg32Rng eventRng,
            List<string> triggeredCauseIds)
        {
            List<EventTemplate> sortedTemplates = new List<EventTemplate>(catalog.Events);
            sortedTemplates.Sort(delegate(EventTemplate a, EventTemplate b) { return string.CompareOrdinal(a.Id, b.Id); });

            List<EventTemplate> highCandidates = new List<EventTemplate>();
            List<Dictionary<string, string>> highBindings = new List<Dictionary<string, string>>();
            List<EventTemplate> normalCandidates = new List<EventTemplate>();
            List<Dictionary<string, string>> normalBindings = new List<Dictionary<string, string>>();
            EventTemplate fallbackTemplate = null;
            Dictionary<string, string> fallbackBinding = null;

            int age = state.Player.AgeYears;
            for (int i = 0; i < sortedTemplates.Count; i++)
            {
                EventTemplate tpl = sortedTemplates[i];
                if (age < tpl.MinAge || age > tpl.MaxAge) continue;

                int count;
                if (tpl.MaxOccurrences > 0 && state.TemplateOccurrenceCounts.TryGetValue(tpl.Id, out count) && count >= tpl.MaxOccurrences)
                {
                    continue;
                }

                int lastTick;
                if (tpl.CooldownTicks > 0 && state.TemplateLastTick.TryGetValue(tpl.Id, out lastTick) && (state.World.CurrentTick - lastTick) < tpl.CooldownTicks)
                {
                    continue;
                }

                Dictionary<string, string> bindings;
                if (!ConditionEvaluator.TryBindActors(state, tpl.Actors, out bindings))
                {
                    continue;
                }

                if (!ConditionEvaluator.Evaluate(state, tpl.Conditions, bindings))
                {
                    continue;
                }

                if (string.Equals(tpl.Priority, "fallback", StringComparison.Ordinal))
                {
                    if (fallbackTemplate == null)
                    {
                        fallbackTemplate = tpl;
                        fallbackBinding = bindings;
                    }
                }
                else if (string.Equals(tpl.Priority, "mandatory", StringComparison.Ordinal) ||
                         string.Equals(tpl.Priority, "high", StringComparison.Ordinal))
                {
                    highCandidates.Add(tpl);
                    highBindings.Add(bindings);
                }
                else
                {
                    normalCandidates.Add(tpl);
                    normalBindings.Add(bindings);
                }
            }

            EventTemplate chosen = null;
            Dictionary<string, string> chosenBindings = null;

            if (highCandidates.Count > 0)
            {
                int idx = PickWeightedIndex(state, highCandidates, eventRng);
                chosen = highCandidates[idx];
                chosenBindings = highBindings[idx];
            }
            else if (normalCandidates.Count > 0)
            {
                int idx = PickWeightedIndex(state, normalCandidates, eventRng);
                chosen = normalCandidates[idx];
                chosenBindings = normalBindings[idx];
            }
            else if (fallbackTemplate != null)
            {
                chosen = fallbackTemplate;
                chosenBindings = fallbackBinding;
            }

            if (chosen == null) return null;

            EventOccurrence occ = new EventOccurrence();
            occ.OccurrenceId = state.AllocateId("occ");
            occ.TemplateId = chosen.Id;
            occ.TemplateVersion = chosen.SchemaVersion;
            occ.Category = chosen.Category;
            occ.Tick = state.World.CurrentTick;
            occ.Title = ConditionEvaluator.FormatText(state, chosen.Title, chosenBindings);
            occ.DescriptionSnapshot = ConditionEvaluator.FormatText(state, chosen.Description, chosenBindings);
            occ.IsPending = true;
            occ.IsMandatory = chosen.IsMandatory || string.Equals(chosen.Priority, "mandatory", StringComparison.Ordinal);

            if (chosenBindings != null)
            {
                foreach (KeyValuePair<string, string> kv in chosenBindings)
                {
                    occ.ActorBindings[kv.Key] = kv.Value;
                }
            }

            for (int c = 0; c < chosen.Choices.Count; c++)
            {
                EventChoiceDefinition ch = chosen.Choices[c];
                bool avail = ch.Requires == null || ConditionEvaluator.Evaluate(state, ch.Requires, chosenBindings);
                occ.ChoicesSnapshot.Add(new EventChoiceSnapshot
                {
                    Id = ch.Id,
                    Label = ConditionEvaluator.FormatText(state, ch.Label, chosenBindings),
                    IsAvailable = avail,
                    DisabledReason = avail ? string.Empty : (ch.UnavailableReason ?? "Chưa đủ điều kiện.")
                });
            }

            // Link causal edges from triggered scheduled effects or matching memories
            for (int i = 0; i < triggeredCauseIds.Count; i++)
            {
                string parentId = triggeredCauseIds[i];
                if (!occ.CauseIds.Contains(parentId))
                {
                    occ.CauseIds.Add(parentId);
                    state.CausalEdges.Add(new CausalEdge
                    {
                        ChildOccurrenceId = occ.OccurrenceId,
                        ParentOccurrenceId = parentId,
                        Reason = "Hệ quả từ quyết định trước đó"
                    });
                }
            }

            for (int m = 0; m < state.Memories.Count; m++)
            {
                MemoryRecord mem = state.Memories[m];
                if (string.IsNullOrEmpty(mem.SourceOccurrenceId)) continue;
                if (chosen.Tags.Contains(mem.Tag) && !occ.CauseIds.Contains(mem.SourceOccurrenceId))
                {
                    occ.CauseIds.Add(mem.SourceOccurrenceId);
                    state.CausalEdges.Add(new CausalEdge
                    {
                        ChildOccurrenceId = occ.OccurrenceId,
                        ParentOccurrenceId = mem.SourceOccurrenceId,
                        Reason = "Liên kết qua ký ức '" + mem.Tag + "'"
                    });
                }
            }

            state.Occurrences.Add(occ);
            state.TemplateLastTick[chosen.Id] = state.World.CurrentTick;
            int prevCount;
            state.TemplateOccurrenceCounts.TryGetValue(chosen.Id, out prevCount);
            state.TemplateOccurrenceCounts[chosen.Id] = prevCount + 1;

            return occ;
        }

        private int PickWeightedIndex(GameState state, List<EventTemplate> candidates, Pcg32Rng eventRng)
        {
            double totalWeight = 0.0;
            double[] weights = new double[candidates.Count];

            for (int i = 0; i < candidates.Count; i++)
            {
                EventTemplate tpl = candidates[i];
                double contextMult = 1.0;
                double memoryMult = 1.0;
                double noveltyMult = state.TemplateOccurrenceCounts.ContainsKey(tpl.Id) ? 0.60 : 1.25;
                double worldMult = 1.0;

                for (int m = 0; m < state.Memories.Count; m++)
                {
                    if (tpl.Tags.Contains(state.Memories[m].Tag))
                    {
                        memoryMult = 1.60;
                        break;
                    }
                }

                double w = Math.Max(0.0, tpl.BaseWeight * ClampDouble(contextMult, 0.25, 3.0)
                    * ClampDouble(memoryMult, 0.25, 3.0)
                    * ClampDouble(noveltyMult, 0.25, 3.0)
                    * ClampDouble(worldMult, 0.25, 3.0));
                weights[i] = w;
                totalWeight += w;
            }

            if (totalWeight <= 0.0) return 0;
            double roll = eventRng.NextDouble() * totalWeight;
            double acc = 0.0;
            for (int i = 0; i < weights.Length; i++)
            {
                acc += weights[i];
                if (roll <= acc) return i;
            }
            return weights.Length - 1;
        }

        private static void UpdateWorldMarket(WorldState world, Pcg32Rng worldRng)
        {
            List<string> keys = new List<string>(world.MarketDemand.Keys);
            keys.Sort(StringComparer.Ordinal);
            int seasonalDelta = (world.QuarterOfYear == 1 || world.QuarterOfYear == 4) ? 2 : -1;

            for (int i = 0; i < keys.Count; i++)
            {
                string key = keys[i];
                int current = world.MarketDemand[key];
                double meanRev = 0.08 * (100 - current);
                int shock = worldRng.NextInt(-5, 6);
                int nextVal = (int)Math.Round(current + meanRev + seasonalDelta + shock, MidpointRounding.AwayFromZero);
                if (nextVal < 60) nextVal = 60;
                if (nextVal > 140) nextVal = 140;
                world.MarketDemand[key] = nextVal;
            }

            int costShock = worldRng.NextInt(-2, 3);
            int nextCost = (int)Math.Round(world.CostIndex + 0.08 * (100 - world.CostIndex) + costShock, MidpointRounding.AwayFromZero);
            if (nextCost < 75) nextCost = 75;
            if (nextCost > 130) nextCost = 130;
            world.CostIndex = nextCost;
        }

        private static void ApplyQuarterlyFinances(GameState state, string commandId, List<string> summaries)
        {
            long income = 0L;
            long support = 0L;
            long essential = 0L;

            if (state.Player.AgeYears < 18)
            {
                support = 150000L; // Family quarterly pocket money
                essential = 50000L;
            }
            else
            {
                income = state.Player.QuarterIncomeVnd;
                if (income == 0L && state.Player.AgeYears <= 22)
                {
                    support = 600000L;
                }
                essential = (long)Math.Round(500000.0 * (state.World.CostIndex / 100.0));
            }

            if (support > 0L)
            {
                ApplyMoneyDelta(state, commandId, support, "Hỗ trợ sinh hoạt theo quý", "family");
            }
            if (income > 0L)
            {
                ApplyMoneyDelta(state, commandId, income, "Thu nhập nghề nghiệp quý " + state.World.QuarterOfYear, "employer");
            }
            if (essential > 0L)
            {
                long payable = Math.Min(state.Player.CashVnd, essential);
                if (payable > 0L)
                {
                    ApplyMoneyDelta(state, commandId, -payable, "Chi phí sinh hoạt thiết yếu", state.Player.Id);
                }
            }
            summaries.Add("Số dư: " + state.Player.CashVnd.ToString("N0", CultureInfo.InvariantCulture) + " VND");
        }

        private static void ApplyMoneyDelta(GameState state, string commandId, long amountVnd, string reason, string actorId)
        {
            long nextBalance = checked(state.Player.CashVnd + amountVnd);
            if (nextBalance < 0L)
            {
                throw new InvalidOperationException("Money invariant violation: negative cash balance.");
            }
            state.Player.CashVnd = nextBalance;
            state.MoneyLedger.Add(new MoneyLedgerEntry
            {
                EntryId = state.AllocateId("led"),
                CommandId = commandId,
                Tick = state.World.CurrentTick,
                AmountVnd = amountVnd,
                Reason = reason,
                ActorId = actorId,
                BalanceAfterVnd = nextBalance
            });
        }

        private static void UpdateRelationship(GameState state, string src, string dst, string field, int delta)
        {
            RelationshipEdge edge = state.FindRelationship(src, dst);
            if (edge == null) return;
            if (string.Equals(field, "trust", StringComparison.Ordinal))
            {
                edge.Trust = Clamp0to100(edge.Trust + delta);
            }
            else
            {
                edge.Closeness = Clamp0to100(edge.Closeness + delta);
            }
            edge.LastInteractionTick = state.World.CurrentTick;
        }

        private static void AddJournal(
            GameState state,
            string category,
            string title,
            string summary,
            string sourceOccurrenceId,
            List<string> causeIds)
        {
            JournalEntry entry = new JournalEntry
            {
                EntryId = state.AllocateId("jrn"),
                Tick = state.World.CurrentTick,
                AgeYears = state.Player.AgeYears,
                Quarter = state.World.QuarterOfYear,
                Category = category,
                Title = title,
                Summary = summary,
                SourceOccurrenceId = sourceOccurrenceId
            };
            if (causeIds != null) entry.CauseIds.AddRange(causeIds);
            state.Journal.Add(entry);
        }

        private static bool IsSkillStat(string stat)
        {
            return string.Equals(stat, StatNames.Knowledge, StringComparison.Ordinal) ||
                   string.Equals(stat, StatNames.CareerSkill, StringComparison.Ordinal) ||
                   string.Equals(stat, StatNames.Creativity, StringComparison.Ordinal) ||
                   string.Equals(stat, StatNames.Social, StringComparison.Ordinal);
        }

        private static int Clamp0to100(int v) { return v < 0 ? 0 : (v > 100 ? 100 : v); }
        private static double ClampDouble(double v, double lo, double hi) { return v < lo ? lo : (v > hi ? hi : v); }

        private static int ParseInt(string s, int fallback)
        {
            int v;
            return int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out v) ? v : fallback;
        }

        private static long ParseLong(string s, long fallback)
        {
            long v;
            return long.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out v) ? v : fallback;
        }
    }
}
