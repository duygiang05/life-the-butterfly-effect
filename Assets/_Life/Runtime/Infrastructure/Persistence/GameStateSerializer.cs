using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Life.Domain.Commands;
using Life.Domain.Model;
using Life.Domain.Simulation;
using Life.Infrastructure.Json;

namespace Life.Infrastructure.Persistence
{
    public static class GameStateSerializer
    {
        public static string SerializeEnvelope(SaveEnvelope env)
        {
            Dictionary<string, object> stateObj = EncodeState(env.State);
            List<object> receiptsObj = new List<object>();
            for (int i = 0; i < env.Receipts.Count; i++)
            {
                CommandReceipt r = env.Receipts[i];
                Dictionary<string, object> rd = new Dictionary<string, object>();
                rd["commandId"] = r.CommandId;
                rd["requestHash"] = r.RequestHash;
                rd["revisionAfter"] = r.RevisionAfter;
                rd["effectSummaries"] = new List<object>(r.EffectSummaries.ToArray());
                receiptsObj.Add(rd);
            }

            Dictionary<string, object> payload = new Dictionary<string, object>();
            payload["state"] = stateObj;
            payload["receipts"] = receiptsObj;
            string payloadJson = SimpleJson.Serialize(payload, false);
            string checksum = ComputeSha256(payloadJson);
            env.ChecksumSha256 = checksum;

            Dictionary<string, object> wrapper = new Dictionary<string, object>();
            wrapper["formatVersion"] = 1;
            wrapper["checksumSha256"] = checksum;
            wrapper["payload"] = payload;
            return SimpleJson.Serialize(wrapper, true);
        }

        public static SaveEnvelope DeserializeEnvelope(string json)
        {
            Dictionary<string, object> wrapper = SimpleJson.AsDict(SimpleJson.Parse(json));
            if (wrapper == null) throw new FormatException("Save file root is not a JSON object.");

            string storedChecksum = SimpleJson.GetString(wrapper, "checksumSha256", string.Empty);
            object payloadObj;
            if (!wrapper.TryGetValue("payload", out payloadObj))
            {
                throw new FormatException("Save file missing payload.");
            }
            Dictionary<string, object> payload = SimpleJson.AsDict(payloadObj);
            if (payload == null) throw new FormatException("Save payload invalid.");

            string computed = ComputeSha256(SimpleJson.Serialize(payload, false));
            if (!string.IsNullOrEmpty(storedChecksum) && !string.Equals(storedChecksum, computed, StringComparison.OrdinalIgnoreCase))
            {
                throw new FormatException("Save checksum mismatch (file corrupted or modified).");
            }

            SaveEnvelope env = new SaveEnvelope();
            env.ChecksumSha256 = computed;

            object stateObj;
            if (!payload.TryGetValue("state", out stateObj))
            {
                throw new FormatException("Save payload missing state.");
            }
            env.State = DecodeState(SimpleJson.AsDict(stateObj));

            object recObj;
            if (payload.TryGetValue("receipts", out recObj))
            {
                List<object> list = SimpleJson.AsList(recObj);
                if (list != null)
                {
                    for (int i = 0; i < list.Count; i++)
                    {
                        Dictionary<string, object> rd = SimpleJson.AsDict(list[i]);
                        if (rd == null) continue;
                        CommandReceipt r = new CommandReceipt
                        {
                            CommandId = SimpleJson.GetString(rd, "commandId", string.Empty),
                            RequestHash = SimpleJson.GetString(rd, "requestHash", string.Empty),
                            RevisionAfter = SimpleJson.GetLong(rd, "revisionAfter", 0L)
                        };
                        object sumObj;
                        if (rd.TryGetValue("effectSummaries", out sumObj))
                        {
                            DecodeStringList(SimpleJson.AsList(sumObj), r.EffectSummaries);
                        }
                        env.Receipts.Add(r);
                    }
                }
            }
            return env;
        }

        public static string SerializePresentation(PresentationState p)
        {
            Dictionary<string, object> d = EncodePresentation(p);
            return SimpleJson.Serialize(d, true);
        }

        public static PresentationState DeserializePresentation(string json)
        {
            return DecodePresentation(SimpleJson.AsDict(SimpleJson.Parse(json)));
        }

        private static Dictionary<string, object> EncodeState(GameState s)
        {
            Dictionary<string, object> d = new Dictionary<string, object>();
            d["saveId"] = s.SaveId;
            d["displayName"] = s.DisplayName;
            d["mode"] = s.Mode;
            d["schemaVersion"] = s.SchemaVersion;
            d["rulesetVersion"] = s.RulesetVersion;
            d["catalogVersion"] = s.CatalogVersion;
            d["rngVersion"] = s.RngVersion;
            d["parentSaveId"] = s.ParentSaveId;
            d["revision"] = s.Revision;
            d["seed"] = s.Seed.ToString(CultureInfo.InvariantCulture);
            d["nextSequenceId"] = s.NextSequenceId;
            d["isLifeCompleted"] = s.IsLifeCompleted;
            d["createdAtUtc"] = s.CreatedAtUtc;
            d["updatedAtUtc"] = s.UpdatedAtUtc;

            Dictionary<string, object> rng = new Dictionary<string, object>();
            rng["world"] = EncodeRng(s.RngStreams.World);
            rng["npc"] = EncodeRng(s.RngStreams.Npc);
            rng["event"] = EncodeRng(s.RngStreams.Event);
            rng["cosmetic"] = EncodeRng(s.RngStreams.Cosmetic);
            d["rngStreams"] = rng;

            d["player"] = EncodePlayer(s.Player);
            d["world"] = EncodeWorld(s.World);
            d["presentation"] = EncodePresentation(s.Presentation);

            List<object> npcs = new List<object>();
            for (int i = 0; i < s.Npcs.Count; i++) npcs.Add(EncodeNpc(s.Npcs[i]));
            d["npcs"] = npcs;

            List<object> rels = new List<object>();
            for (int i = 0; i < s.Relationships.Count; i++)
            {
                RelationshipEdge r = s.Relationships[i];
                rels.Add(new Dictionary<string, object>
                {
                    { "sourceId", r.SourceId }, { "targetId", r.TargetId },
                    { "relationshipType", r.RelationshipType }, { "closeness", r.Closeness },
                    { "trust", r.Trust }, { "lastInteractionTick", r.LastInteractionTick }
                });
            }
            d["relationships"] = rels;

            List<object> mems = new List<object>();
            for (int i = 0; i < s.Memories.Count; i++)
            {
                MemoryRecord m = s.Memories[i];
                mems.Add(new Dictionary<string, object>
                {
                    { "memoryId", m.MemoryId }, { "actorId", m.ActorId }, { "otherActorId", m.OtherActorId },
                    { "tick", m.Tick }, { "tag", m.Tag }, { "valence", m.Valence },
                    { "importance", m.Importance }, { "sourceOccurrenceId", m.SourceOccurrenceId }
                });
            }
            d["memories"] = mems;

            List<object> occs = new List<object>();
            for (int i = 0; i < s.Occurrences.Count; i++) occs.Add(EncodeOccurrence(s.Occurrences[i]));
            d["occurrences"] = occs;

            List<object> edges = new List<object>();
            for (int i = 0; i < s.CausalEdges.Count; i++)
            {
                CausalEdge e = s.CausalEdges[i];
                edges.Add(new Dictionary<string, object>
                {
                    { "childOccurrenceId", e.ChildOccurrenceId },
                    { "parentOccurrenceId", e.ParentOccurrenceId },
                    { "reason", e.Reason }
                });
            }
            d["causalEdges"] = edges;

            List<object> schs = new List<object>();
            for (int i = 0; i < s.ScheduledEffects.Count; i++) schs.Add(EncodeScheduled(s.ScheduledEffects[i]));
            d["scheduledEffects"] = schs;

            List<object> ledgers = new List<object>();
            for (int i = 0; i < s.MoneyLedger.Count; i++)
            {
                MoneyLedgerEntry l = s.MoneyLedger[i];
                ledgers.Add(new Dictionary<string, object>
                {
                    { "entryId", l.EntryId }, { "commandId", l.CommandId }, { "tick", l.Tick },
                    { "amountVnd", l.AmountVnd }, { "reason", l.Reason },
                    { "actorId", l.ActorId }, { "balanceAfterVnd", l.BalanceAfterVnd }
                });
            }
            d["moneyLedger"] = ledgers;

            List<object> journal = new List<object>();
            for (int i = 0; i < s.Journal.Count; i++)
            {
                JournalEntry j = s.Journal[i];
                journal.Add(new Dictionary<string, object>
                {
                    { "entryId", j.EntryId }, { "tick", j.Tick }, { "ageYears", j.AgeYears },
                    { "quarter", j.Quarter }, { "category", j.Category }, { "title", j.Title },
                    { "summary", j.Summary }, { "sourceOccurrenceId", j.SourceOccurrenceId },
                    { "causeIds", new List<object>(j.CauseIds.ToArray()) }
                });
            }
            d["journal"] = journal;

            Dictionary<string, object> lastTick = new Dictionary<string, object>();
            foreach (KeyValuePair<string, int> kv in s.TemplateLastTick) lastTick[kv.Key] = kv.Value;
            d["templateLastTick"] = lastTick;

            Dictionary<string, object> counts = new Dictionary<string, object>();
            foreach (KeyValuePair<string, int> kv in s.TemplateOccurrenceCounts) counts[kv.Key] = kv.Value;
            d["templateOccurrenceCounts"] = counts;

            return d;
        }

        private static GameState DecodeState(Dictionary<string, object> d)
        {
            GameState s = new GameState();
            s.SaveId = SimpleJson.GetString(d, "saveId", string.Empty);
            s.DisplayName = SimpleJson.GetString(d, "displayName", string.Empty);
            s.Mode = SimpleJson.GetString(d, "mode", "solo");
            s.SchemaVersion = SimpleJson.GetInt(d, "schemaVersion", 1);
            s.RulesetVersion = SimpleJson.GetString(d, "rulesetVersion", GameState.CurrentRulesetVersion);
            s.CatalogVersion = SimpleJson.GetString(d, "catalogVersion", "0.1.0");
            s.RngVersion = SimpleJson.GetString(d, "rngVersion", Pcg32Rng.AlgorithmVersion);
            s.ParentSaveId = SimpleJson.GetString(d, "parentSaveId", null);
            s.Revision = SimpleJson.GetLong(d, "revision", 0L);
            s.Seed = SimpleJson.GetULong(d, "seed", 1UL);
            s.NextSequenceId = SimpleJson.GetInt(d, "nextSequenceId", 0);
            s.IsLifeCompleted = SimpleJson.GetBool(d, "isLifeCompleted", false);
            s.CreatedAtUtc = SimpleJson.GetString(d, "createdAtUtc", string.Empty);
            s.UpdatedAtUtc = SimpleJson.GetString(d, "updatedAtUtc", string.Empty);

            object obj;
            if (d.TryGetValue("rngStreams", out obj))
            {
                Dictionary<string, object> r = SimpleJson.AsDict(obj);
                if (r != null)
                {
                    object sub;
                    if (r.TryGetValue("world", out sub)) s.RngStreams.World = DecodeRng(SimpleJson.AsDict(sub));
                    if (r.TryGetValue("npc", out sub)) s.RngStreams.Npc = DecodeRng(SimpleJson.AsDict(sub));
                    if (r.TryGetValue("event", out sub)) s.RngStreams.Event = DecodeRng(SimpleJson.AsDict(sub));
                    if (r.TryGetValue("cosmetic", out sub)) s.RngStreams.Cosmetic = DecodeRng(SimpleJson.AsDict(sub));
                }
            }

            if (d.TryGetValue("player", out obj)) s.Player = DecodePlayer(SimpleJson.AsDict(obj));
            if (d.TryGetValue("world", out obj)) s.World = DecodeWorld(SimpleJson.AsDict(obj));
            if (d.TryGetValue("presentation", out obj)) s.Presentation = DecodePresentation(SimpleJson.AsDict(obj));

            if (d.TryGetValue("npcs", out obj))
            {
                List<object> list = SimpleJson.AsList(obj);
                if (list != null)
                {
                    for (int i = 0; i < list.Count; i++) s.Npcs.Add(DecodeNpc(SimpleJson.AsDict(list[i])));
                }
            }

            if (d.TryGetValue("relationships", out obj))
            {
                List<object> list = SimpleJson.AsList(obj);
                if (list != null)
                {
                    for (int i = 0; i < list.Count; i++)
                    {
                        Dictionary<string, object> rd = SimpleJson.AsDict(list[i]);
                        if (rd == null) continue;
                        s.Relationships.Add(new RelationshipEdge
                        {
                            SourceId = SimpleJson.GetString(rd, "sourceId", string.Empty),
                            TargetId = SimpleJson.GetString(rd, "targetId", string.Empty),
                            RelationshipType = SimpleJson.GetString(rd, "relationshipType", "friend"),
                            Closeness = SimpleJson.GetInt(rd, "closeness", 0),
                            Trust = SimpleJson.GetInt(rd, "trust", 0),
                            LastInteractionTick = SimpleJson.GetInt(rd, "lastInteractionTick", 0)
                        });
                    }
                }
            }

            if (d.TryGetValue("memories", out obj))
            {
                List<object> list = SimpleJson.AsList(obj);
                if (list != null)
                {
                    for (int i = 0; i < list.Count; i++)
                    {
                        Dictionary<string, object> md = SimpleJson.AsDict(list[i]);
                        if (md == null) continue;
                        s.Memories.Add(new MemoryRecord
                        {
                            MemoryId = SimpleJson.GetString(md, "memoryId", string.Empty),
                            ActorId = SimpleJson.GetString(md, "actorId", string.Empty),
                            OtherActorId = SimpleJson.GetString(md, "otherActorId", string.Empty),
                            Tick = SimpleJson.GetInt(md, "tick", 0),
                            Tag = SimpleJson.GetString(md, "tag", string.Empty),
                            Valence = SimpleJson.GetInt(md, "valence", 0),
                            Importance = SimpleJson.GetInt(md, "importance", 0),
                            SourceOccurrenceId = SimpleJson.GetString(md, "sourceOccurrenceId", null)
                        });
                    }
                }
            }

            if (d.TryGetValue("occurrences", out obj))
            {
                List<object> list = SimpleJson.AsList(obj);
                if (list != null)
                {
                    for (int i = 0; i < list.Count; i++) s.Occurrences.Add(DecodeOccurrence(SimpleJson.AsDict(list[i])));
                }
            }

            if (d.TryGetValue("causalEdges", out obj))
            {
                List<object> list = SimpleJson.AsList(obj);
                if (list != null)
                {
                    for (int i = 0; i < list.Count; i++)
                    {
                        Dictionary<string, object> ed = SimpleJson.AsDict(list[i]);
                        if (ed == null) continue;
                        s.CausalEdges.Add(new CausalEdge
                        {
                            ChildOccurrenceId = SimpleJson.GetString(ed, "childOccurrenceId", string.Empty),
                            ParentOccurrenceId = SimpleJson.GetString(ed, "parentOccurrenceId", string.Empty),
                            Reason = SimpleJson.GetString(ed, "reason", string.Empty)
                        });
                    }
                }
            }

            if (d.TryGetValue("scheduledEffects", out obj))
            {
                List<object> list = SimpleJson.AsList(obj);
                if (list != null)
                {
                    for (int i = 0; i < list.Count; i++) s.ScheduledEffects.Add(DecodeScheduled(SimpleJson.AsDict(list[i])));
                }
            }

            if (d.TryGetValue("moneyLedger", out obj))
            {
                List<object> list = SimpleJson.AsList(obj);
                if (list != null)
                {
                    for (int i = 0; i < list.Count; i++)
                    {
                        Dictionary<string, object> ld = SimpleJson.AsDict(list[i]);
                        if (ld == null) continue;
                        s.MoneyLedger.Add(new MoneyLedgerEntry
                        {
                            EntryId = SimpleJson.GetString(ld, "entryId", string.Empty),
                            CommandId = SimpleJson.GetString(ld, "commandId", string.Empty),
                            Tick = SimpleJson.GetInt(ld, "tick", 0),
                            AmountVnd = SimpleJson.GetLong(ld, "amountVnd", 0L),
                            Reason = SimpleJson.GetString(ld, "reason", string.Empty),
                            ActorId = SimpleJson.GetString(ld, "actorId", string.Empty),
                            BalanceAfterVnd = SimpleJson.GetLong(ld, "balanceAfterVnd", 0L)
                        });
                    }
                }
            }

            if (d.TryGetValue("journal", out obj))
            {
                List<object> list = SimpleJson.AsList(obj);
                if (list != null)
                {
                    for (int i = 0; i < list.Count; i++)
                    {
                        Dictionary<string, object> jd = SimpleJson.AsDict(list[i]);
                        if (jd == null) continue;
                        JournalEntry j = new JournalEntry
                        {
                            EntryId = SimpleJson.GetString(jd, "entryId", string.Empty),
                            Tick = SimpleJson.GetInt(jd, "tick", 0),
                            AgeYears = SimpleJson.GetInt(jd, "ageYears", 0),
                            Quarter = SimpleJson.GetInt(jd, "quarter", 1),
                            Category = SimpleJson.GetString(jd, "category", string.Empty),
                            Title = SimpleJson.GetString(jd, "title", string.Empty),
                            Summary = SimpleJson.GetString(jd, "summary", string.Empty),
                            SourceOccurrenceId = SimpleJson.GetString(jd, "sourceOccurrenceId", null)
                        };
                        object cObj;
                        if (jd.TryGetValue("causeIds", out cObj)) DecodeStringList(SimpleJson.AsList(cObj), j.CauseIds);
                        s.Journal.Add(j);
                    }
                }
            }

            if (d.TryGetValue("templateLastTick", out obj)) DecodeIntDict(SimpleJson.AsDict(obj), s.TemplateLastTick);
            if (d.TryGetValue("templateOccurrenceCounts", out obj)) DecodeIntDict(SimpleJson.AsDict(obj), s.TemplateOccurrenceCounts);

            // Schema migration: cleanly upgrade v1 saves to v2 while preserving all progress
            if (s.SchemaVersion < GameState.CurrentSchemaVersion)
            {
                if (s.Player.Projects == null) s.Player.Projects = new List<ProjectProgress>();
                s.SchemaVersion = GameState.CurrentSchemaVersion;
            }

            return s;
        }

        private static Dictionary<string, object> EncodeRng(RngStreamState r)
        {
            return new Dictionary<string, object>
            {
                { "state", r.State.ToString(CultureInfo.InvariantCulture) },
                { "inc", r.Inc.ToString(CultureInfo.InvariantCulture) }
            };
        }

        private static RngStreamState DecodeRng(Dictionary<string, object> d)
        {
            return new RngStreamState(
                SimpleJson.GetULong(d, "state", 0UL),
                SimpleJson.GetULong(d, "inc", 1UL));
        }

        private static Dictionary<string, object> EncodeAppearance(AppearanceProfile a)
        {
            return new Dictionary<string, object>
            {
                { "baseIndex", a.BaseIndex },
                { "hairIndex", a.HairIndex },
                { "outfitIndex", a.OutfitIndex },
                { "accessoryIndex", a.AccessoryIndex }
            };
        }

        private static AppearanceProfile DecodeAppearance(Dictionary<string, object> d)
        {
            if (d == null) return new AppearanceProfile();
            return new AppearanceProfile
            {
                BaseIndex = SimpleJson.GetInt(d, "baseIndex", 0),
                HairIndex = SimpleJson.GetInt(d, "hairIndex", 0),
                OutfitIndex = SimpleJson.GetInt(d, "outfitIndex", 0),
                AccessoryIndex = SimpleJson.GetInt(d, "accessoryIndex", 0)
            };
        }

        private static Dictionary<string, object> EncodePlayer(PlayerState p)
        {
            Dictionary<string, object> stats = new Dictionary<string, object>();
            foreach (KeyValuePair<string, int> kv in p.Stats) stats[kv.Key] = kv.Value;

            List<object> opps = new List<object>();
            for (int i = 0; i < p.Opportunities.Count; i++)
            {
                OpportunityRecord o = p.Opportunities[i];
                opps.Add(new Dictionary<string, object>
                {
                    { "id", o.Id }, { "title", o.Title }, { "category", o.Category },
                    { "unlockedTick", o.UnlockedTick }, { "expiresTick", o.ExpiresTick },
                    { "sourceOccurrenceId", o.SourceOccurrenceId }
                });
            }

            List<object> prjs = new List<object>();
            for (int i = 0; i < p.Projects.Count; i++)
            {
                ProjectProgress pr = p.Projects[i];
                prjs.Add(new Dictionary<string, object>
                {
                    { "projectId", pr.ProjectId }, { "currentStep", pr.CurrentStep },
                    { "totalSteps", pr.TotalSteps }, { "startedTick", pr.StartedTick },
                    { "completedTick", pr.CompletedTick }, { "isCompleted", pr.IsCompleted }
                });
            }

            return new Dictionary<string, object>
            {
                { "id", p.Id }, { "name", p.Name }, { "pronoun", p.Pronoun },
                { "background", p.Background }, { "difficultyMode", p.DifficultyMode },
                { "ageQuarters", p.AgeQuarters }, { "appearance", EncodeAppearance(p.Appearance) },
                { "stats", stats }, { "cashVnd", p.CashVnd }, { "assetValueVnd", p.AssetValueVnd },
                { "liabilitiesVnd", p.LiabilitiesVnd }, { "apCurrent", p.ApCurrent }, { "apMax", p.ApMax },
                { "educationStatus", p.EducationStatus }, { "careerId", p.CareerId }, { "careerLevel", p.CareerLevel },
                { "quarterIncomeVnd", p.QuarterIncomeVnd }, { "currentGoal", p.CurrentGoal },
                { "flags", new List<object>(p.Flags.ToArray()) },
                { "opportunities", opps },
                { "achievements", new List<object>(p.Achievements.ToArray()) },
                { "projects", prjs }
            };
        }

        private static PlayerState DecodePlayer(Dictionary<string, object> d)
        {
            PlayerState p = new PlayerState();
            if (d == null) return p;
            p.Id = SimpleJson.GetString(d, "id", "player");
            p.Name = SimpleJson.GetString(d, "name", "Minh An");
            p.Pronoun = SimpleJson.GetString(d, "pronoun", "bạn");
            p.Background = SimpleJson.GetString(d, "background", "neighborhood_balanced");
            p.DifficultyMode = SimpleJson.GetString(d, "difficultyMode", "standard");
            p.AgeQuarters = SimpleJson.GetInt(d, "ageQuarters", AgeHelper.StartAgeQuarters);
            p.CashVnd = SimpleJson.GetLong(d, "cashVnd", 0L);
            p.AssetValueVnd = SimpleJson.GetLong(d, "assetValueVnd", 0L);
            p.LiabilitiesVnd = SimpleJson.GetLong(d, "liabilitiesVnd", 0L);
            p.ApCurrent = SimpleJson.GetInt(d, "apCurrent", 3);
            p.ApMax = SimpleJson.GetInt(d, "apMax", 3);
            p.EducationStatus = SimpleJson.GetString(d, "educationStatus", "elementary");
            p.CareerId = SimpleJson.GetString(d, "careerId", "none");
            p.CareerLevel = SimpleJson.GetInt(d, "careerLevel", 0);
            p.QuarterIncomeVnd = SimpleJson.GetLong(d, "quarterIncomeVnd", 0L);
            p.CurrentGoal = SimpleJson.GetString(d, "currentGoal", string.Empty);

            object obj;
            if (d.TryGetValue("appearance", out obj)) p.Appearance = DecodeAppearance(SimpleJson.AsDict(obj));
            if (d.TryGetValue("stats", out obj)) DecodeIntDict(SimpleJson.AsDict(obj), p.Stats);
            if (d.TryGetValue("flags", out obj)) DecodeStringList(SimpleJson.AsList(obj), p.Flags);
            if (d.TryGetValue("achievements", out obj)) DecodeStringList(SimpleJson.AsList(obj), p.Achievements);
            if (d.TryGetValue("opportunities", out obj))
            {
                List<object> list = SimpleJson.AsList(obj);
                if (list != null)
                {
                    for (int i = 0; i < list.Count; i++)
                    {
                        Dictionary<string, object> od = SimpleJson.AsDict(list[i]);
                        if (od == null) continue;
                        p.Opportunities.Add(new OpportunityRecord
                        {
                            Id = SimpleJson.GetString(od, "id", string.Empty),
                            Title = SimpleJson.GetString(od, "title", string.Empty),
                            Category = SimpleJson.GetString(od, "category", string.Empty),
                            UnlockedTick = SimpleJson.GetInt(od, "unlockedTick", 0),
                            ExpiresTick = SimpleJson.GetInt(od, "expiresTick", 0),
                            SourceOccurrenceId = SimpleJson.GetString(od, "sourceOccurrenceId", null)
                        });
                    }
                }
            }
            if (d.TryGetValue("projects", out obj))
            {
                List<object> list = SimpleJson.AsList(obj);
                if (list != null)
                {
                    for (int i = 0; i < list.Count; i++)
                    {
                        Dictionary<string, object> pd = SimpleJson.AsDict(list[i]);
                        if (pd == null) continue;
                        p.Projects.Add(new ProjectProgress
                        {
                            ProjectId = SimpleJson.GetString(pd, "projectId", string.Empty),
                            CurrentStep = SimpleJson.GetInt(pd, "currentStep", 0),
                            TotalSteps = SimpleJson.GetInt(pd, "totalSteps", 3),
                            StartedTick = SimpleJson.GetInt(pd, "startedTick", 0),
                            CompletedTick = SimpleJson.GetInt(pd, "completedTick", 0),
                            IsCompleted = SimpleJson.GetBool(pd, "isCompleted", false)
                        });
                    }
                }
            }
            return p;
        }

        private static Dictionary<string, object> EncodeWorld(WorldState w)
        {
            Dictionary<string, object> market = new Dictionary<string, object>();
            foreach (KeyValuePair<string, int> kv in w.MarketDemand) market[kv.Key] = kv.Value;
            return new Dictionary<string, object>
            {
                { "startYear", w.StartYear }, { "currentTick", w.CurrentTick },
                { "regionName", w.RegionName }, { "costIndex", w.CostIndex },
                { "marketDemand", market }, { "activeTrendSummary", w.ActiveTrendSummary }
            };
        }

        private static WorldState DecodeWorld(Dictionary<string, object> d)
        {
            WorldState w = new WorldState();
            if (d == null) return w;
            w.StartYear = SimpleJson.GetInt(d, "startYear", 2030);
            w.CurrentTick = SimpleJson.GetInt(d, "currentTick", 0);
            w.RegionName = SimpleJson.GetString(d, "regionName", "Phường Nắng Mới");
            w.CostIndex = SimpleJson.GetInt(d, "costIndex", 100);
            w.ActiveTrendSummary = SimpleJson.GetString(d, "activeTrendSummary", string.Empty);
            object obj;
            if (d.TryGetValue("marketDemand", out obj)) DecodeIntDict(SimpleJson.AsDict(obj), w.MarketDemand);
            return w;
        }

        private static Dictionary<string, object> EncodeNpc(NpcState n)
        {
            return new Dictionary<string, object>
            {
                { "id", n.Id }, { "name", n.Name }, { "role", n.Role },
                { "ageQuarters", n.AgeQuarters }, { "homeLocationId", n.HomeLocationId },
                { "currentLocationId", n.CurrentLocationId }, { "occupation", n.Occupation },
                { "currentGoal", n.CurrentGoal }, { "knowledge", n.Knowledge },
                { "careerSkill", n.CareerSkill }, { "social", n.Social }, { "energy", n.Energy },
                { "curiosity", n.Curiosity }, { "persistence", n.Persistence },
                { "lastActionId", n.LastActionId }, { "lastActionSummary", n.LastActionSummary },
                { "lastUpdatedTick", n.LastUpdatedTick }, { "isActive", n.IsActive },
                { "appearance", EncodeAppearance(n.Appearance) }
            };
        }

        private static NpcState DecodeNpc(Dictionary<string, object> d)
        {
            NpcState n = new NpcState();
            if (d == null) return n;
            n.Id = SimpleJson.GetString(d, "id", string.Empty);
            n.Name = SimpleJson.GetString(d, "name", string.Empty);
            n.Role = SimpleJson.GetString(d, "role", "friend");
            n.AgeQuarters = SimpleJson.GetInt(d, "ageQuarters", 24);
            n.HomeLocationId = SimpleJson.GetString(d, "homeLocationId", "neighborhood");
            n.CurrentLocationId = SimpleJson.GetString(d, "currentLocationId", "neighborhood");
            n.Occupation = SimpleJson.GetString(d, "occupation", string.Empty);
            n.CurrentGoal = SimpleJson.GetString(d, "currentGoal", string.Empty);
            n.Knowledge = SimpleJson.GetInt(d, "knowledge", 40);
            n.CareerSkill = SimpleJson.GetInt(d, "careerSkill", 20);
            n.Social = SimpleJson.GetInt(d, "social", 40);
            n.Energy = SimpleJson.GetInt(d, "energy", 80);
            n.Curiosity = SimpleJson.GetInt(d, "curiosity", 50);
            n.Persistence = SimpleJson.GetInt(d, "persistence", 50);
            n.LastActionId = SimpleJson.GetString(d, "lastActionId", string.Empty);
            n.LastActionSummary = SimpleJson.GetString(d, "lastActionSummary", string.Empty);
            n.LastUpdatedTick = SimpleJson.GetInt(d, "lastUpdatedTick", 0);
            n.IsActive = SimpleJson.GetBool(d, "isActive", true);
            object obj;
            if (d.TryGetValue("appearance", out obj)) n.Appearance = DecodeAppearance(SimpleJson.AsDict(obj));
            return n;
        }

        private static Dictionary<string, object> EncodeOccurrence(EventOccurrence o)
        {
            Dictionary<string, object> bindings = new Dictionary<string, object>();
            foreach (KeyValuePair<string, string> kv in o.ActorBindings) bindings[kv.Key] = kv.Value;

            List<object> choices = new List<object>();
            for (int i = 0; i < o.ChoicesSnapshot.Count; i++)
            {
                EventChoiceSnapshot c = o.ChoicesSnapshot[i];
                choices.Add(new Dictionary<string, object>
                {
                    { "id", c.Id }, { "label", c.Label },
                    { "isAvailable", c.IsAvailable }, { "disabledReason", c.DisabledReason }
                });
            }

            return new Dictionary<string, object>
            {
                { "occurrenceId", o.OccurrenceId }, { "templateId", o.TemplateId },
                { "templateVersion", o.TemplateVersion }, { "category", o.Category },
                { "tick", o.Tick }, { "title", o.Title },
                { "descriptionSnapshot", o.DescriptionSnapshot },
                { "actorBindings", bindings }, { "choicesSnapshot", choices },
                { "resolvedChoiceId", o.ResolvedChoiceId }, { "resolvedChoiceLabel", o.ResolvedChoiceLabel },
                { "causeIds", new List<object>(o.CauseIds.ToArray()) },
                { "appliedEffectSummaries", new List<object>(o.AppliedEffectSummaries.ToArray()) },
                { "isPending", o.IsPending }, { "isMandatory", o.IsMandatory }
            };
        }

        private static EventOccurrence DecodeOccurrence(Dictionary<string, object> d)
        {
            EventOccurrence o = new EventOccurrence();
            if (d == null) return o;
            o.OccurrenceId = SimpleJson.GetString(d, "occurrenceId", string.Empty);
            o.TemplateId = SimpleJson.GetString(d, "templateId", string.Empty);
            o.TemplateVersion = SimpleJson.GetInt(d, "templateVersion", 1);
            o.Category = SimpleJson.GetString(d, "category", "general");
            o.Tick = SimpleJson.GetInt(d, "tick", 0);
            o.Title = SimpleJson.GetString(d, "title", string.Empty);
            o.DescriptionSnapshot = SimpleJson.GetString(d, "descriptionSnapshot", string.Empty);
            o.ResolvedChoiceId = SimpleJson.GetString(d, "resolvedChoiceId", null);
            o.ResolvedChoiceLabel = SimpleJson.GetString(d, "resolvedChoiceLabel", null);
            o.IsPending = SimpleJson.GetBool(d, "isPending", false);
            o.IsMandatory = SimpleJson.GetBool(d, "isMandatory", false);

            object obj;
            if (d.TryGetValue("actorBindings", out obj)) DecodeStringDict(SimpleJson.AsDict(obj), o.ActorBindings);
            if (d.TryGetValue("causeIds", out obj)) DecodeStringList(SimpleJson.AsList(obj), o.CauseIds);
            if (d.TryGetValue("appliedEffectSummaries", out obj)) DecodeStringList(SimpleJson.AsList(obj), o.AppliedEffectSummaries);
            if (d.TryGetValue("choicesSnapshot", out obj))
            {
                List<object> list = SimpleJson.AsList(obj);
                if (list != null)
                {
                    for (int i = 0; i < list.Count; i++)
                    {
                        Dictionary<string, object> cd = SimpleJson.AsDict(list[i]);
                        if (cd == null) continue;
                        o.ChoicesSnapshot.Add(new EventChoiceSnapshot
                        {
                            Id = SimpleJson.GetString(cd, "id", string.Empty),
                            Label = SimpleJson.GetString(cd, "label", string.Empty),
                            IsAvailable = SimpleJson.GetBool(cd, "isAvailable", true),
                            DisabledReason = SimpleJson.GetString(cd, "disabledReason", string.Empty)
                        });
                    }
                }
            }
            return o;
        }

        private static Dictionary<string, object> EncodeScheduled(ScheduledEffect s)
        {
            Dictionary<string, object> bindings = new Dictionary<string, object>();
            foreach (KeyValuePair<string, string> kv in s.ActorBindings) bindings[kv.Key] = kv.Value;
            return new Dictionary<string, object>
            {
                { "effectId", s.EffectId }, { "sourceOccurrenceId", s.SourceOccurrenceId },
                { "dueTick", s.DueTick }, { "expiresTick", s.ExpiresTick }, { "status", s.Status },
                { "effectType", s.EffectType }, { "stat", s.Stat }, { "targetSlot", s.TargetSlot },
                { "field", s.Field }, { "key", s.Key }, { "text", s.Text },
                { "longValue", s.LongValue }, { "intValue", s.IntValue },
                { "requiredFlag", s.RequiredFlag }, { "requiredMemoryTag", s.RequiredMemoryTag },
                { "requiredActorSlot", s.RequiredActorSlot }, { "minRelationshipTrust", s.MinRelationshipTrust },
                { "actorBindings", bindings }, { "skipReason", s.SkipReason }
            };
        }

        private static ScheduledEffect DecodeScheduled(Dictionary<string, object> d)
        {
            ScheduledEffect s = new ScheduledEffect();
            if (d == null) return s;
            s.EffectId = SimpleJson.GetString(d, "effectId", string.Empty);
            s.SourceOccurrenceId = SimpleJson.GetString(d, "sourceOccurrenceId", null);
            s.DueTick = SimpleJson.GetInt(d, "dueTick", 0);
            s.ExpiresTick = SimpleJson.GetInt(d, "expiresTick", 0);
            s.Status = SimpleJson.GetString(d, "status", "pending");
            s.EffectType = SimpleJson.GetString(d, "effectType", string.Empty);
            s.Stat = SimpleJson.GetString(d, "stat", string.Empty);
            s.TargetSlot = SimpleJson.GetString(d, "targetSlot", string.Empty);
            s.Field = SimpleJson.GetString(d, "field", string.Empty);
            s.Key = SimpleJson.GetString(d, "key", string.Empty);
            s.Text = SimpleJson.GetString(d, "text", string.Empty);
            s.LongValue = SimpleJson.GetLong(d, "longValue", 0L);
            s.IntValue = SimpleJson.GetInt(d, "intValue", 0);
            s.RequiredFlag = SimpleJson.GetString(d, "requiredFlag", string.Empty);
            s.RequiredMemoryTag = SimpleJson.GetString(d, "requiredMemoryTag", string.Empty);
            s.RequiredActorSlot = SimpleJson.GetString(d, "requiredActorSlot", string.Empty);
            s.MinRelationshipTrust = SimpleJson.GetInt(d, "minRelationshipTrust", 0);
            s.SkipReason = SimpleJson.GetString(d, "skipReason", string.Empty);
            object obj;
            if (d.TryGetValue("actorBindings", out obj)) DecodeStringDict(SimpleJson.AsDict(obj), s.ActorBindings);
            return s;
        }

        private static Dictionary<string, object> EncodePresentation(PresentationState p)
        {
            return new Dictionary<string, object>
            {
                { "locationId", p.LocationId }, { "spawnId", p.SpawnId },
                { "gridX", p.GridX }, { "gridY", p.GridY }, { "version", p.Version }
            };
        }

        private static PresentationState DecodePresentation(Dictionary<string, object> d)
        {
            PresentationState p = new PresentationState();
            if (d == null) return p;
            p.LocationId = SimpleJson.GetString(d, "locationId", "neighborhood");
            p.SpawnId = SimpleJson.GetString(d, "spawnId", "home_door");
            p.GridX = SimpleJson.GetInt(d, "gridX", 8);
            p.GridY = SimpleJson.GetInt(d, "gridY", 20);
            p.Version = SimpleJson.GetInt(d, "version", 1);
            return p;
        }

        private static void DecodeStringList(List<object> list, List<string> target)
        {
            if (list == null) return;
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] != null) target.Add(list[i].ToString());
            }
        }

        private static void DecodeIntDict(Dictionary<string, object> src, Dictionary<string, int> dst)
        {
            if (src == null) return;
            foreach (KeyValuePair<string, object> kv in src)
            {
                if (kv.Value != null) dst[kv.Key] = Convert.ToInt32(kv.Value, CultureInfo.InvariantCulture);
            }
        }

        private static void DecodeStringDict(Dictionary<string, object> src, Dictionary<string, string> dst)
        {
            if (src == null) return;
            foreach (KeyValuePair<string, object> kv in src)
            {
                dst[kv.Key] = kv.Value != null ? kv.Value.ToString() : string.Empty;
            }
        }

        private static string ComputeSha256(string input)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(input));
                StringBuilder sb = new StringBuilder(64);
                for (int i = 0; i < bytes.Length; i++) sb.Append(bytes[i].ToString("x2", CultureInfo.InvariantCulture));
                return sb.ToString();
            }
        }
    }
}
