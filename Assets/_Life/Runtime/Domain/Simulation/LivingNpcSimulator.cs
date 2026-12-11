using System;
using System.Collections.Generic;
using Life.Domain.Model;

namespace Life.Domain.Simulation
{
    /// <summary>
    /// Living NPC Utility AI simulator (GDD Section 7).
    /// Operates purely on domain state in deterministic sorted NPC ID order,
    /// completely independent of Unity scenes or frame updates.
    /// </summary>
    public static class LivingNpcSimulator
    {
        private sealed class NpcActionOption
        {
            public string ActionId;
            public string LocationId;
            public double GoalFit;
            public double NeedFit;
            public double PersonalityFit;
            public double OpportunityFit;
            public double CostPenalty;
        }

        public static List<string> SimulateQuarter(GameState state, Pcg32Rng npcRng)
        {
            List<string> summaries = new List<string>();
            List<NpcState> sortedNpcs = new List<NpcState>(state.Npcs);
            sortedNpcs.Sort(delegate(NpcState a, NpcState b) { return string.CompareOrdinal(a.Id, b.Id); });

            // Compute intents on snapshot of world state at start of phase, then apply in deterministic order
            Dictionary<string, string> chosenActions = new Dictionary<string, string>(StringComparer.Ordinal);
            Dictionary<string, string> chosenLocations = new Dictionary<string, string>(StringComparer.Ordinal);

            int techDemand;
            if (!state.World.MarketDemand.TryGetValue("technology", out techDemand)) techDemand = 100;
            int eduDemand;
            if (!state.World.MarketDemand.TryGetValue("education", out eduDemand)) eduDemand = 100;

            for (int i = 0; i < sortedNpcs.Count; i++)
            {
                NpcState npc = sortedNpcs[i];
                if (!npc.IsActive) continue;

                List<NpcActionOption> options = BuildEligibleActions(npc, techDemand, eduDemand);
                string bestActionId = "rest";
                string bestLoc = npc.HomeLocationId ?? "neighborhood";
                double bestScore = double.NegativeInfinity;

                for (int o = 0; o < options.Count; o++)
                {
                    NpcActionOption opt = options[o];
                    double noise = (npcRng.NextDouble() * 0.10) - 0.05; // [-0.05, 0.05]
                    double score = (0.35 * opt.GoalFit)
                                 + (0.25 * opt.NeedFit)
                                 + (0.20 * opt.PersonalityFit)
                                 + (0.20 * opt.OpportunityFit)
                                 - opt.CostPenalty
                                 + noise;

                    if (score > bestScore || (Math.Abs(score - bestScore) < 1e-9 && string.CompareOrdinal(opt.ActionId, bestActionId) < 0))
                    {
                        bestScore = score;
                        bestActionId = opt.ActionId;
                        bestLoc = opt.LocationId;
                    }
                }

                chosenActions[npc.Id] = bestActionId;
                chosenLocations[npc.Id] = bestLoc;
            }

            // Apply chosen intents deterministically
            for (int i = 0; i < sortedNpcs.Count; i++)
            {
                NpcState npc = sortedNpcs[i];
                if (!npc.IsActive) continue;

                npc.AgeQuarters++;
                npc.LastUpdatedTick = state.World.CurrentTick;

                string actionId = chosenActions[npc.Id];
                npc.CurrentLocationId = chosenLocations[npc.Id];
                npc.LastActionId = actionId;

                switch (actionId)
                {
                    case "study":
                        npc.Knowledge = ClampStat(npc.Knowledge + 3);
                        npc.Energy = ClampStat(npc.Energy - 12);
                        npc.LastActionSummary = npc.Name + " dành quý này tự học tại thư viện.";
                        break;
                    case "work_project":
                        npc.CareerSkill = ClampStat(npc.CareerSkill + 4);
                        npc.Energy = ClampStat(npc.Energy - 15);
                        npc.LastActionSummary = npc.Name + " tập trung phát triển kỹ năng và dự án mới.";
                        break;
                    case "community":
                        npc.Social = ClampStat(npc.Social + 3);
                        npc.Energy = ClampStat(npc.Energy - 10);
                        npc.LastActionSummary = npc.Name + " tham gia hoạt động cộng đồng tại công viên.";
                        break;
                    case "mentor_or_teach":
                        npc.Social = ClampStat(npc.Social + 2);
                        npc.Knowledge = ClampStat(npc.Knowledge + 2);
                        npc.Energy = ClampStat(npc.Energy - 10);
                        npc.LastActionSummary = npc.Name + " chia sẻ kinh nghiệm học tập với mọi người.";
                        break;
                    default: // rest
                        npc.Energy = ClampStat(npc.Energy + 22);
                        npc.LastActionSummary = npc.Name + " nghỉ ngơi và sắp xếp lại kế hoạch.";
                        break;
                }

                // Dynamic goal / occupation evolution across age stages
                UpdateNpcLifecycle(state, npc);
                summaries.Add(npc.LastActionSummary);
            }

            // Gentle relationship distance decay when not interacting for 3+ quarters
            for (int r = 0; r < state.Relationships.Count; r++)
            {
                RelationshipEdge edge = state.Relationships[r];
                int ticksSince = state.World.CurrentTick - edge.LastInteractionTick;
                if (ticksSince >= 3)
                {
                    int decay = string.Equals(edge.RelationshipType, "family", StringComparison.Ordinal) ? 0 : 1;
                    if (decay > 0 && edge.Closeness > 15)
                    {
                        edge.Closeness = ClampStat(edge.Closeness - decay);
                    }
                }
            }

            return summaries;
        }

        private static List<NpcActionOption> BuildEligibleActions(NpcState npc, int techDemand, int eduDemand)
        {
            List<NpcActionOption> list = new List<NpcActionOption>();
            double lowEnergyNeed = Clamp01((60.0 - npc.Energy) / 60.0);
            double curiosityNorm = Clamp01(npc.Curiosity / 100.0);
            double persistenceNorm = Clamp01(npc.Persistence / 100.0);
            double socialNorm = Clamp01(npc.Social / 100.0);

            // Always eligible fallback: rest
            list.Add(new NpcActionOption
            {
                ActionId = "rest",
                LocationId = npc.HomeLocationId ?? "home",
                GoalFit = 0.20,
                NeedFit = lowEnergyNeed,
                PersonalityFit = 0.30,
                OpportunityFit = 0.20,
                CostPenalty = 0.0
            });

            if (npc.Energy >= 25)
            {
                list.Add(new NpcActionOption
                {
                    ActionId = "study",
                    LocationId = "library",
                    GoalFit = (npc.CurrentGoal != null && npc.CurrentGoal.IndexOf("học", StringComparison.OrdinalIgnoreCase) >= 0) ? 0.90 : 0.45,
                    NeedFit = Clamp01((80.0 - npc.Knowledge) / 80.0),
                    PersonalityFit = curiosityNorm,
                    OpportunityFit = Clamp01(eduDemand / 140.0),
                    CostPenalty = 0.12
                });

                list.Add(new NpcActionOption
                {
                    ActionId = "community",
                    LocationId = "park",
                    GoalFit = (npc.CurrentGoal != null && npc.CurrentGoal.IndexOf("cộng đồng", StringComparison.OrdinalIgnoreCase) >= 0) ? 0.85 : 0.40,
                    NeedFit = Clamp01((75.0 - npc.Social) / 75.0),
                    PersonalityFit = socialNorm,
                    OpportunityFit = 0.55,
                    CostPenalty = 0.10
                });
            }

            if (npc.Energy >= 30 && npc.AgeYears >= 12)
            {
                list.Add(new NpcActionOption
                {
                    ActionId = "work_project",
                    LocationId = npc.AgeYears >= 18 ? "workplace" : "school",
                    GoalFit = (npc.CurrentGoal != null && (npc.CurrentGoal.IndexOf("dự án", StringComparison.OrdinalIgnoreCase) >= 0 || npc.CurrentGoal.IndexOf("nghề", StringComparison.OrdinalIgnoreCase) >= 0)) ? 0.92 : 0.50,
                    NeedFit = Clamp01((85.0 - npc.CareerSkill) / 85.0),
                    PersonalityFit = persistenceNorm,
                    OpportunityFit = Clamp01(techDemand / 140.0),
                    CostPenalty = 0.15
                });
            }

            if (npc.Energy >= 25 && (string.Equals(npc.Role, "mentor", StringComparison.Ordinal) || npc.Knowledge >= 55))
            {
                list.Add(new NpcActionOption
                {
                    ActionId = "mentor_or_teach",
                    LocationId = "school",
                    GoalFit = string.Equals(npc.Role, "mentor", StringComparison.Ordinal) ? 0.90 : 0.35,
                    NeedFit = 0.45,
                    PersonalityFit = (curiosityNorm + socialNorm) * 0.5,
                    OpportunityFit = Clamp01(eduDemand / 140.0),
                    CostPenalty = 0.10
                });
            }

            return list;
        }

        private static void UpdateNpcLifecycle(GameState state, NpcState npc)
        {
            if (string.Equals(npc.Role, "friend", StringComparison.Ordinal))
            {
                if (npc.AgeYears >= 18 && string.Equals(npc.Occupation, "Học sinh", StringComparison.Ordinal))
                {
                    npc.Occupation = npc.Knowledge >= 50 ? "Sinh viên công nghệ" : "Học nghề sáng tạo";
                    npc.CurrentGoal = "Xây dựng dự án đầu tay";
                    AddNpcMilestoneJournal(state, npc, npc.Name + " vừa bước vào chặng đường mới: " + npc.Occupation + ".");
                }
                else if (npc.AgeYears >= 23 && npc.Occupation.IndexOf("Sinh viên", StringComparison.Ordinal) >= 0)
                {
                    npc.Occupation = "Kỹ sư phần mềm";
                    npc.CurrentGoal = "Tìm cộng sự làm dự án cộng đồng";
                    AddNpcMilestoneJournal(state, npc, npc.Name + " đã tốt nghiệp và trở thành " + npc.Occupation + ".");
                }
                else if (npc.AgeYears >= 35 && string.Equals(npc.Occupation, "Kỹ sư phần mềm", StringComparison.Ordinal))
                {
                    npc.Occupation = "Trưởng nhóm công nghệ";
                    npc.CurrentGoal = "Dẫn dắt các bạn trẻ trong khu phố";
                    AddNpcMilestoneJournal(state, npc, npc.Name + " được tín nhiệm làm " + npc.Occupation + ".");
                }
            }
            else if (npc.AgeYears >= 65 && npc.Occupation.IndexOf("Nghỉ hưu", StringComparison.Ordinal) < 0)
            {
                npc.Occupation = "Nghỉ hưu & cố vấn khu phố";
                npc.CurrentGoal = "Chia sẻ kinh nghiệm sống với thế hệ trẻ";
            }
        }

        private static void AddNpcMilestoneJournal(GameState state, NpcState npc, string summary)
        {
            if (state == null || state.Journal == null) return;
            state.Journal.Add(new JournalEntry
            {
                EntryId = state.AllocateId("jrn"),
                Tick = state.World.CurrentTick,
                AgeYears = state.Player.AgeYears,
                Quarter = state.World.QuarterOfYear,
                Category = "community",
                Title = "Tin khu phố: " + npc.Name,
                Summary = summary
            });
        }

        private static int ClampStat(int v)
        {
            if (v < 0) return 0;
            if (v > 100) return 100;
            return v;
        }

        private static double Clamp01(double v)
        {
            if (v < 0.0) return 0.0;
            if (v > 1.0) return 1.0;
            return v;
        }
    }
}
