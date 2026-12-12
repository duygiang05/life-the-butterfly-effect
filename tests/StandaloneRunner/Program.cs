using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using System.Xml;
using Life.Application;
using Life.Domain.Commands;
using Life.Domain.Economy;
using Life.Domain.Events;
using Life.Domain.Model;
using Life.Domain.Simulation;
using Life.Domain.World;
using Life.Infrastructure.Catalog;
using Life.Infrastructure.Persistence;

namespace Life.Tests.StandaloneRunner
{
    internal static class AssertEx
    {
        public static void IsTrue(bool condition, string message)
        {
            if (!condition) throw new Exception("Assertion failed: " + message);
        }

        public static void AreEqual<T>(T expected, T actual, string message)
        {
            if (!EqualityComparer<T>.Default.Equals(expected, actual))
            {
                throw new Exception("Assertion failed (" + message + "): expected [" + expected + "] but got [" + actual + "]");
            }
        }

        public static void AreNotEqual<T>(T notExpected, T actual, string message)
        {
            if (EqualityComparer<T>.Default.Equals(notExpected, actual))
            {
                throw new Exception("Assertion failed (" + message + "): expected value different from [" + notExpected + "]");
            }
        }
    }

    internal sealed class TestCaseResult
    {
        public string Name;
        public bool Passed;
        public long ElapsedMs;
        public string FailureMessage;
    }

    internal static class Program
    {
        private static string _catalogDir;

        private static int Main(string[] args)
        {
            string xmlPath = null;
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "--catalog" && i + 1 < args.Length) _catalogDir = args[++i];
                else if (args[i] == "--xml" && i + 1 < args.Length) xmlPath = args[++i];
            }

            if (string.IsNullOrEmpty(_catalogDir))
            {
                _catalogDir = Path.Combine(Directory.GetCurrentDirectory(), "Assets", "StreamingAssets", "LifeCatalog");
            }

            List<KeyValuePair<string, Action>> tests = new List<KeyValuePair<string, Action>>
            {
                new KeyValuePair<string, Action>("Pcg32_GoldenVector_And_StreamIsolation", Test_Pcg32_GoldenVector),
                new KeyValuePair<string, Action>("CatalogValidator_ValidatesRealM1Catalog", Test_CatalogValidator_ValidM1),
                new KeyValuePair<string, Action>("CatalogValidator_RejectsInvalidTemplates", Test_CatalogValidator_RejectsInvalid),
                new KeyValuePair<string, Action>("CreateLife_And_MoneyLedger_Invariant", Test_CreateLife_And_Ledger),
                new KeyValuePair<string, Action>("PerformActivity_SameCommand_ApAndCash", Test_PerformActivity),
                new KeyValuePair<string, Action>("AdvanceQuarter_FourQuarters_And_PendingBlock", Test_AdvanceFourQuarters),
                new KeyValuePair<string, Action>("ButterflyEffect_Memory_DelayedEffect_CausalLink", Test_ButterflyEffectChain),
                new KeyValuePair<string, Action>("LivingNpc_IndependentOfScene", Test_LivingNpcIndependent),
                new KeyValuePair<string, Action>("SaveLoad_MidPendingEvent_ExactHash", Test_SaveLoadMidPendingEvent),
                new KeyValuePair<string, Action>("IdempotentCommand_Replay_And_Mismatch", Test_IdempotentCommand),
                new KeyValuePair<string, Action>("CorruptSave_AutomaticBackupRecovery", Test_CorruptSaveRecovery),
                new KeyValuePair<string, Action>("PresentationSave_IndependentOfRevision", Test_PresentationSave),
                new KeyValuePair<string, Action>("Determinism_SameSeedSameHash_And_Divergence", Test_DeterminismAndDivergence),
                new KeyValuePair<string, Action>("IsometricGridMap_Connectivity_And_AStar", Test_MapAndAStar),
                new KeyValuePair<string, Action>("M2_Education_Career_And_Biography", Test_M2_EducationCareerBiography),
                new KeyValuePair<string, Action>("M4_Shop_And_MultiQuarterProjects", Test_M4_ShopAndProjects),
                new KeyValuePair<string, Action>("M5_255Events_Achievements_And_AlternateBranch", Test_M5_BranchAndAchievements),
                new KeyValuePair<string, Action>("M6_SaveExportImport_And_V1Migration", Test_M6_BackupAndMigration),
                new KeyValuePair<string, Action>("Benchmark_1000SeededLives_FullLifecycle", Test_Stress1000Lives)
            };

            List<TestCaseResult> results = new List<TestCaseResult>();
            int passed = 0;
            int failed = 0;

            Console.WriteLine("=== LIFE Pure C# Domain & Integration Test Suite (" + tests.Count + " tests) ===");
            for (int i = 0; i < tests.Count; i++)
            {
                string name = tests[i].Key;
                Stopwatch sw = Stopwatch.StartNew();
                TestCaseResult tr = new TestCaseResult { Name = name };
                try
                {
                    tests[i].Value();
                    sw.Stop();
                    tr.Passed = true;
                    tr.ElapsedMs = sw.ElapsedMilliseconds;
                    passed++;
                    Console.WriteLine("  [PASS] " + name + " (" + tr.ElapsedMs + " ms)");
                }
                catch (Exception ex)
                {
                    sw.Stop();
                    tr.Passed = false;
                    tr.ElapsedMs = sw.ElapsedMilliseconds;
                    tr.FailureMessage = ex.ToString();
                    failed++;
                    Console.WriteLine("  [FAIL] " + name + " (" + tr.ElapsedMs + " ms): " + ex.Message);
                }
                results.Add(tr);
            }

            Console.WriteLine(string.Format(CultureInfo.InvariantCulture, "Summary: {0} passed, {1} failed, {2} total.", passed, failed, results.Count));

            if (!string.IsNullOrEmpty(xmlPath))
            {
                WriteJUnitXml(xmlPath, results, passed, failed);
            }

            return failed == 0 ? 0 : 1;
        }

        private static GameCatalog LoadM1Catalog()
        {
            return new FileCatalogRepository(_catalogDir).LoadCatalog();
        }

        private static string CreateTempSaveDir()
        {
            string dir = Path.Combine(Path.GetTempPath(), "life_test_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            return dir;
        }

        private static void CleanupDir(string dir)
        {
            try { if (Directory.Exists(dir)) Directory.Delete(dir, true); } catch { }
        }

        private static void Test_Pcg32_GoldenVector()
        {
            Pcg32Rng rng1 = new Pcg32Rng(42UL, 54UL);
            Pcg32Rng rng2 = new Pcg32Rng(42UL, 54UL);
            // Reference PCG32(42, 54) first output is 2707161783 (0xa15c02b7)
            uint first = rng1.NextUInt32();
            AssertEx.AreEqual(2707161783u, first, "PCG32 golden vector #1");
            AssertEx.AreEqual(first, rng2.NextUInt32(), "PCG32 repeatability");

            RngStreamState saved = rng1.CaptureState();
            uint second = rng1.NextUInt32();
            Pcg32Rng resumed = new Pcg32Rng(saved);
            AssertEx.AreEqual(second, resumed.NextUInt32(), "PCG32 state resume");

            DeterministicRngSet set = DeterministicRngSet.CreateFromSeed(20261212UL);
            AssertEx.AreNotEqual(set.OpenWorld().NextUInt32(), set.OpenNpc().NextUInt32(), "Isolated streams differ");
        }

        private static void Test_CatalogValidator_ValidM1()
        {
            GameCatalog catalog = LoadM1Catalog();
            CatalogValidationResult res = CatalogValidator.Validate(catalog);
            AssertEx.IsTrue(res.IsValid, "Real V1.0 catalog must be valid. First error: " + (res.Errors.Count > 0 ? res.Errors[0].ToString() : ""));
            AssertEx.AreEqual(255, catalog.Events.Count, "Offline 1.0 has 255 event templates");
            AssertEx.AreEqual(12, catalog.Npcs.Count, "Offline 1.0 has 12 Living NPCs");
            AssertEx.IsTrue(catalog.Activities.Count >= 14, "Offline 1.0 has 14+ activities");
            AssertEx.IsTrue(catalog.Locations.Count >= 7, "Offline 1.0 has 7 locations");
        }

        private static void Test_CatalogValidator_RejectsInvalid()
        {
            GameCatalog bad = new GameCatalog { CatalogVersion = "bad", SchemaVersion = 1 };
            bad.Events.Add(new EventTemplate
            {
                Id = "dup.event",
                SchemaVersion = 1,
                Category = "test",
                MinAge = 20,
                MaxAge = 10, // invalid age range
                CooldownTicks = -1, // negative cooldown
                Title = "Hi {{missing.name}}", // undeclared placeholder
                Description = "Desc",
                Choices = new List<EventChoiceDefinition>
                {
                    new EventChoiceDefinition
                    {
                        Id = "c1",
                        Label = "Conditional only",
                        Requires = new ConditionDefinition { Type = "statAtLeast", Stat = "not_a_stat", Value = 10 },
                        Effects = new List<EffectDefinition>
                        {
                            new EffectDefinition { Type = "relationshipDelta", Target = "ghost", Field = "trust", Delta = 5 }
                        }
                    }
                }
            });
            bad.Events.Add(new EventTemplate { Id = "dup.event", SchemaVersion = 1, Category = "test", MinAge = 6, MaxAge = 10, Title = "T", Description = "D" });

            CatalogValidationResult res = CatalogValidator.Validate(bad);
            AssertEx.IsTrue(!res.IsValid, "Invalid catalog must fail");
            AssertEx.IsTrue(res.Errors.Count >= 6, "Should catch multiple specific errors, got " + res.Errors.Count);
        }

        private static void Test_CreateLife_And_Ledger()
        {
            string dir = CreateTempSaveDir();
            try
            {
                LocalGameGateway gw = new LocalGameGateway(new LifeSimulationEngine(), new AtomicJsonSaveStore(dir), LoadM1Catalog());
                GameCommand cmd = new GameCommand
                {
                    CommandId = "cmd-create-1",
                    SaveId = "slot_1",
                    Type = CommandTypes.CreateLife,
                    Payload = new Dictionary<string, string> { { "playerName", "Minh An" }, { "seed", "12345" } }
                };
                CommandResult res = gw.ExecuteAsync(cmd, CancellationToken.None).GetAwaiter().GetResult();
                AssertEx.IsTrue(res.Success, "CreateLife succeeded");
                AssertEx.AreEqual(6, res.Snapshot.State.Player.AgeYears, "Starts at age 6");
                AssertEx.AreEqual(3, res.Snapshot.State.Player.ApCurrent, "Starts with 3 AP");
                AssertEx.AreEqual(300000L, res.Snapshot.State.Player.CashVnd, "Initial cash 300k VND");
                AssertEx.AreEqual(1, res.Snapshot.State.MoneyLedger.Count, "Initial ledger entry recorded");
                AssertEx.AreEqual(300000L, res.Snapshot.State.MoneyLedger[0].BalanceAfterVnd, "Ledger balance matches cash");
                AssertEx.AreEqual(12, res.Snapshot.State.Npcs.Count, "12 Living NPCs instantiated");
            }
            finally { CleanupDir(dir); }
        }

        private static void Test_PerformActivity()
        {
            string dir = CreateTempSaveDir();
            try
            {
                LocalGameGateway gw = new LocalGameGateway(new LifeSimulationEngine(), new AtomicJsonSaveStore(dir), LoadM1Catalog());
                CommandResult c = gw.ExecuteAsync(new GameCommand
                {
                    CommandId = "c0", SaveId = "slot_act", Type = CommandTypes.CreateLife,
                    Payload = new Dictionary<string, string> { { "playerName", "An" }, { "seed", "777" } }
                }, CancellationToken.None).GetAwaiter().GetResult();

                int kBefore = c.Snapshot.State.Player.GetStat(StatNames.Knowledge);
                long cashBefore = c.Snapshot.State.Player.CashVnd;

                CommandResult a1 = gw.ExecuteAsync(new GameCommand
                {
                    CommandId = "c1", SaveId = "slot_act", ExpectedRevision = c.RevisionAfter,
                    Type = CommandTypes.PerformActivity,
                    Payload = new Dictionary<string, string> { { "activityId", "act_shop_buy_book" } }
                }, CancellationToken.None).GetAwaiter().GetResult();

                AssertEx.IsTrue(a1.Success, "Activity succeeded");
                AssertEx.AreEqual(2, a1.Snapshot.State.Player.ApCurrent, "AP deducted by 1");
                AssertEx.AreEqual(cashBefore - 80000L, a1.Snapshot.State.Player.CashVnd, "Cash deducted through ledger");
                AssertEx.IsTrue(a1.Snapshot.State.Player.GetStat(StatNames.Knowledge) > kBefore, "Knowledge increased");

                // Spend remaining 2 AP on creative project, then verify 4th AP attempt fails cleanly
                CommandResult a2 = gw.ExecuteAsync(new GameCommand
                {
                    CommandId = "c2", SaveId = "slot_act", ExpectedRevision = a1.RevisionAfter,
                    Type = CommandTypes.PerformActivity,
                    Payload = new Dictionary<string, string> { { "activityId", "act_creative_project" } }
                }, CancellationToken.None).GetAwaiter().GetResult();
                AssertEx.IsTrue(a2.Success, "2-AP project succeeded");
                AssertEx.AreEqual(0, a2.Snapshot.State.Player.ApCurrent, "0 AP left");

                CommandResult a3 = gw.ExecuteAsync(new GameCommand
                {
                    CommandId = "c3", SaveId = "slot_act", ExpectedRevision = a2.RevisionAfter,
                    Type = CommandTypes.PerformActivity,
                    Payload = new Dictionary<string, string> { { "activityId", "act_read_book_home" } }
                }, CancellationToken.None).GetAwaiter().GetResult();
                AssertEx.IsTrue(!a3.Success, "Should reject when 0 AP");
                AssertEx.AreEqual(ErrorCodes.InsufficientAp, a3.Error.Code, "Error code INSUFFICIENT_AP");
            }
            finally { CleanupDir(dir); }
        }

        private static void Test_AdvanceFourQuarters()
        {
            string dir = CreateTempSaveDir();
            try
            {
                LocalGameGateway gw = new LocalGameGateway(new LifeSimulationEngine(), new AtomicJsonSaveStore(dir), LoadM1Catalog());
                CommandResult r = gw.ExecuteAsync(new GameCommand
                {
                    CommandId = "q-init", SaveId = "slot_q4", Type = CommandTypes.CreateLife,
                    Payload = new Dictionary<string, string> { { "playerName", "Linh" }, { "seed", "999" } }
                }, CancellationToken.None).GetAwaiter().GetResult();

                long rev = r.RevisionAfter;
                for (int q = 1; q <= 4; q++)
                {
                    r = gw.ExecuteAsync(new GameCommand
                    {
                        CommandId = "adv-" + q, SaveId = "slot_q4", ExpectedRevision = rev,
                        Type = CommandTypes.AdvanceQuarter
                    }, CancellationToken.None).GetAwaiter().GetResult();
                    AssertEx.IsTrue(r.Success, "Advance quarter " + q);
                    rev = r.RevisionAfter;

                    EventOccurrence pending = r.Snapshot.State.GetPendingOccurrence();
                    if (pending != null && pending.IsMandatory)
                    {
                        // Confirm advancing while mandatory event pending is blocked
                        CommandResult blocked = gw.ExecuteAsync(new GameCommand
                        {
                            CommandId = "adv-blocked-" + q, SaveId = "slot_q4", ExpectedRevision = rev,
                            Type = CommandTypes.AdvanceQuarter
                        }, CancellationToken.None).GetAwaiter().GetResult();
                        AssertEx.IsTrue(!blocked.Success && blocked.Error.Code == ErrorCodes.PendingEventRequired, "Blocked on pending mandatory event");

                        // Resolve with first available choice
                        string choiceId = pending.ChoicesSnapshot[0].Id;
                        r = gw.ExecuteAsync(new GameCommand
                        {
                            CommandId = "res-" + q, SaveId = "slot_q4", ExpectedRevision = rev,
                            Type = CommandTypes.ResolveEvent,
                            Payload = new Dictionary<string, string> { { "occurrenceId", pending.OccurrenceId }, { "choiceId", choiceId } }
                        }, CancellationToken.None).GetAwaiter().GetResult();
                        AssertEx.IsTrue(r.Success, "Resolved event in quarter " + q);
                        rev = r.RevisionAfter;
                    }
                }

                AssertEx.AreEqual(7, r.Snapshot.State.Player.AgeYears, "After 4 quarters, age is 7");
                AssertEx.AreEqual(4, r.Snapshot.State.World.CurrentTick, "World tick is 4");
                AssertEx.AreEqual(3, r.Snapshot.State.Player.ApCurrent, "AP reset to 3");
            }
            finally { CleanupDir(dir); }
        }

        private static void Test_ButterflyEffectChain()
        {
            string dir = CreateTempSaveDir();
            try
            {
                LocalGameGateway gw = new LocalGameGateway(new LifeSimulationEngine(), new AtomicJsonSaveStore(dir), LoadM1Catalog());
                CommandResult r = gw.ExecuteAsync(new GameCommand
                {
                    CommandId = "bf-0", SaveId = "slot_bf", Type = CommandTypes.CreateLife,
                    Payload = new Dictionary<string, string> { { "playerName", "An" }, { "seed", "2026" } }
                }, CancellationToken.None).GetAwaiter().GetResult();

                // Quarter 1 triggers high-priority education.help_friend.v1
                r = gw.ExecuteAsync(new GameCommand
                {
                    CommandId = "bf-q1", SaveId = "slot_bf", ExpectedRevision = r.RevisionAfter,
                    Type = CommandTypes.AdvanceQuarter
                }, CancellationToken.None).GetAwaiter().GetResult();

                EventOccurrence firstEvent = r.Snapshot.State.GetPendingOccurrence();
                AssertEx.IsTrue(firstEvent != null, "Expected pending event on Q1");
                AssertEx.AreEqual("education.help_friend.v1", firstEvent.TemplateId, "High priority study help event fires");

                // Choose 'help' -> creates memory + delayed effect due in +2 ticks (tick 3)
                r = gw.ExecuteAsync(new GameCommand
                {
                    CommandId = "bf-res1", SaveId = "slot_bf", ExpectedRevision = r.RevisionAfter,
                    Type = CommandTypes.ResolveEvent,
                    Payload = new Dictionary<string, string> { { "occurrenceId", firstEvent.OccurrenceId }, { "choiceId", "help" } }
                }, CancellationToken.None).GetAwaiter().GetResult();
                AssertEx.IsTrue(r.Success, "Resolved help_friend");
                AssertEx.IsTrue(r.Snapshot.State.Memories.Exists(delegate(MemoryRecord m) { return m.Tag == "helped_friend_study"; }), "Memory created");
                AssertEx.AreEqual(1, r.Snapshot.State.ScheduledEffects.Count, "Scheduled effect created");
                AssertEx.AreEqual("pending", r.Snapshot.State.ScheduledEffects[0].Status, "Scheduled effect pending");

                // Advance Q2 & resolve
                r = gw.ExecuteAsync(new GameCommand { CommandId = "bf-q2", SaveId = "slot_bf", ExpectedRevision = r.RevisionAfter, Type = CommandTypes.AdvanceQuarter }, CancellationToken.None).GetAwaiter().GetResult();
                EventOccurrence q2Ev = r.Snapshot.State.GetPendingOccurrence();
                if (q2Ev != null)
                {
                    r = gw.ExecuteAsync(new GameCommand
                    {
                        CommandId = "bf-res2", SaveId = "slot_bf", ExpectedRevision = r.RevisionAfter, Type = CommandTypes.ResolveEvent,
                        Payload = new Dictionary<string, string> { { "occurrenceId", q2Ev.OccurrenceId }, { "choiceId", q2Ev.ChoicesSnapshot[0].Id } }
                    }, CancellationToken.None).GetAwaiter().GetResult();
                }

                // Advance Q3 -> scheduled effect dueTick=3 fires, sets study_partner_followup, triggers butterfly.study_followup.v1!
                r = gw.ExecuteAsync(new GameCommand { CommandId = "bf-q3", SaveId = "slot_bf", ExpectedRevision = r.RevisionAfter, Type = CommandTypes.AdvanceQuarter }, CancellationToken.None).GetAwaiter().GetResult();
                AssertEx.AreEqual("applied", r.Snapshot.State.ScheduledEffects[0].Status, "Scheduled effect applied on Q3");
                AssertEx.IsTrue(r.Snapshot.State.Player.HasFlag("study_partner_followup"), "Delayed flag set");

                EventOccurrence payoff = r.Snapshot.State.GetPendingOccurrence();
                AssertEx.IsTrue(payoff != null, "Payoff event generated");
                AssertEx.AreEqual("butterfly.study_followup.v1", payoff.TemplateId, "Butterfly payoff event fired");
                AssertEx.IsTrue(payoff.CauseIds.Contains(firstEvent.OccurrenceId), "Causal link traces back to help_friend occurrence");
                AssertEx.IsTrue(r.Snapshot.State.CausalEdges.Count > 0, "CausalEdge recorded");
            }
            finally { CleanupDir(dir); }
        }

        private static void Test_LivingNpcIndependent()
        {
            string dir = CreateTempSaveDir();
            try
            {
                LocalGameGateway gw = new LocalGameGateway(new LifeSimulationEngine(), new AtomicJsonSaveStore(dir), LoadM1Catalog());
                CommandResult r = gw.ExecuteAsync(new GameCommand
                {
                    CommandId = "npc-0", SaveId = "slot_npc", Type = CommandTypes.CreateLife,
                    Payload = new Dictionary<string, string> { { "playerName", "An" }, { "seed", "4242" } }
                }, CancellationToken.None).GetAwaiter().GetResult();

                int namKnowledgeStart = r.Snapshot.State.FindNpc("npc_nam").Knowledge;
                int namAgeStart = r.Snapshot.State.FindNpc("npc_nam").AgeQuarters;

                for (int q = 1; q <= 4; q++)
                {
                    r = gw.ExecuteAsync(new GameCommand { CommandId = "npc-q" + q, SaveId = "slot_npc", ExpectedRevision = r.RevisionAfter, Type = CommandTypes.AdvanceQuarter }, CancellationToken.None).GetAwaiter().GetResult();
                    EventOccurrence ev = r.Snapshot.State.GetPendingOccurrence();
                    if (ev != null)
                    {
                        r = gw.ExecuteAsync(new GameCommand
                        {
                            CommandId = "npc-r" + q, SaveId = "slot_npc", ExpectedRevision = r.RevisionAfter, Type = CommandTypes.ResolveEvent,
                            Payload = new Dictionary<string, string> { { "occurrenceId", ev.OccurrenceId }, { "choiceId", ev.ChoicesSnapshot[ev.ChoicesSnapshot.Count - 1].Id } }
                        }, CancellationToken.None).GetAwaiter().GetResult();
                    }
                }

                NpcState namAfter = r.Snapshot.State.FindNpc("npc_nam");
                AssertEx.AreEqual(namAgeStart + 4, namAfter.AgeQuarters, "NPC aged 4 quarters without scene");
                AssertEx.AreEqual(4, namAfter.LastUpdatedTick, "NPC updated on tick 4");
                AssertEx.IsTrue(!string.IsNullOrEmpty(namAfter.LastActionId), "NPC selected Utility AI actions");
                AssertEx.IsTrue(namAfter.Knowledge >= namKnowledgeStart, "NPC progressed stats");
            }
            finally { CleanupDir(dir); }
        }

        private static void Test_SaveLoadMidPendingEvent()
        {
            string dir = CreateTempSaveDir();
            try
            {
                GameCatalog cat = LoadM1Catalog();
                LocalGameGateway gw1 = new LocalGameGateway(new LifeSimulationEngine(), new AtomicJsonSaveStore(dir), cat);
                CommandResult r = gw1.ExecuteAsync(new GameCommand
                {
                    CommandId = "sl-0", SaveId = "slot_mid", Type = CommandTypes.CreateLife,
                    Payload = new Dictionary<string, string> { { "playerName", "Minh" }, { "seed", "5555" } }
                }, CancellationToken.None).GetAwaiter().GetResult();

                r = gw1.ExecuteAsync(new GameCommand
                {
                    CommandId = "sl-q1", SaveId = "slot_mid", ExpectedRevision = r.RevisionAfter,
                    Type = CommandTypes.AdvanceQuarter
                }, CancellationToken.None).GetAwaiter().GetResult();

                string hashBefore = r.Snapshot.CanonicalHash;
                EventOccurrence pendingBefore = r.Snapshot.State.GetPendingOccurrence();
                AssertEx.IsTrue(pendingBefore != null, "Pending event exists before reload");

                // Simulate cold app restart with brand-new gateway & save store
                LocalGameGateway gw2 = new LocalGameGateway(new LifeSimulationEngine(), new AtomicJsonSaveStore(dir), cat);
                GameSnapshot loaded = gw2.LoadSaveAsync("slot_mid", CancellationToken.None).GetAwaiter().GetResult();
                AssertEx.IsTrue(loaded != null, "Reloaded snapshot");
                AssertEx.AreEqual(hashBefore, loaded.CanonicalHash, "Canonical hash identical after save/load mid-event");
                EventOccurrence pendingAfter = loaded.State.GetPendingOccurrence();
                AssertEx.IsTrue(pendingAfter != null && pendingAfter.OccurrenceId == pendingBefore.OccurrenceId, "Pending event preserved");
                AssertEx.AreEqual(pendingBefore.ChoicesSnapshot.Count, pendingAfter.ChoicesSnapshot.Count, "Choices preserved");
            }
            finally { CleanupDir(dir); }
        }

        private static void Test_IdempotentCommand()
        {
            string dir = CreateTempSaveDir();
            try
            {
                LocalGameGateway gw = new LocalGameGateway(new LifeSimulationEngine(), new AtomicJsonSaveStore(dir), LoadM1Catalog());
                CommandResult c = gw.ExecuteAsync(new GameCommand
                {
                    CommandId = "idem-0", SaveId = "slot_idem", Type = CommandTypes.CreateLife,
                    Payload = new Dictionary<string, string> { { "playerName", "An" }, { "seed", "100" } }
                }, CancellationToken.None).GetAwaiter().GetResult();

                GameCommand actCmd = new GameCommand
                {
                    CommandId = "idem-act-1", SaveId = "slot_idem", ExpectedRevision = c.RevisionAfter,
                    Type = CommandTypes.PerformActivity,
                    Payload = new Dictionary<string, string> { { "activityId", "act_shop_buy_book" } }
                };

                CommandResult first = gw.ExecuteAsync(actCmd, CancellationToken.None).GetAwaiter().GetResult();
                AssertEx.IsTrue(first.Success && !first.WasIdempotentReplay, "First execution applied");
                long cashAfterFirst = first.Snapshot.State.Player.CashVnd;

                // Replay exact same commandId + payload -> must NOT double-deduct money or AP
                CommandResult replay = gw.ExecuteAsync(actCmd, CancellationToken.None).GetAwaiter().GetResult();
                AssertEx.IsTrue(replay.Success && replay.WasIdempotentReplay, "Replay detected");
                AssertEx.AreEqual(cashAfterFirst, replay.Snapshot.State.Player.CashVnd, "No double money deduction");
                AssertEx.AreEqual(first.RevisionAfter, replay.RevisionAfter, "Revision unchanged on replay");

                // Reuse same commandId with DIFFERENT payload -> must reject
                GameCommand tampered = new GameCommand
                {
                    CommandId = "idem-act-1", SaveId = "slot_idem", ExpectedRevision = c.RevisionAfter,
                    Type = CommandTypes.PerformActivity,
                    Payload = new Dictionary<string, string> { { "activityId", "act_rest_home" } }
                };
                CommandResult mismatch = gw.ExecuteAsync(tampered, CancellationToken.None).GetAwaiter().GetResult();
                AssertEx.IsTrue(!mismatch.Success, "Tampered duplicate command rejected");
                AssertEx.AreEqual(ErrorCodes.DuplicateCommandMismatch, mismatch.Error.Code, "DUPLICATE_COMMAND_MISMATCH");
            }
            finally { CleanupDir(dir); }
        }

        private static void Test_CorruptSaveRecovery()
        {
            string dir = CreateTempSaveDir();
            try
            {
                GameCatalog cat = LoadM1Catalog();
                LocalGameGateway gw1 = new LocalGameGateway(new LifeSimulationEngine(), new AtomicJsonSaveStore(dir), cat);
                CommandResult c = gw1.ExecuteAsync(new GameCommand
                {
                    CommandId = "cor-0", SaveId = "slot_corrupt", Type = CommandTypes.CreateLife,
                    Payload = new Dictionary<string, string> { { "playerName", "Khang" }, { "seed", "321" } }
                }, CancellationToken.None).GetAwaiter().GetResult();

                // Second commit creates .bak of rev 1
                gw1.ExecuteAsync(new GameCommand
                {
                    CommandId = "cor-1", SaveId = "slot_corrupt", ExpectedRevision = c.RevisionAfter,
                    Type = CommandTypes.PerformActivity,
                    Payload = new Dictionary<string, string> { { "activityId", "act_read_book_home" } }
                }, CancellationToken.None).GetAwaiter().GetResult();

                // Corrupt the primary file
                File.WriteAllText(Path.Combine(dir, "slot_corrupt.life.json"), "{ corrupted_json !!!");

                LocalGameGateway gw2 = new LocalGameGateway(new LifeSimulationEngine(), new AtomicJsonSaveStore(dir), cat);
                GameSnapshot recovered = gw2.LoadSaveAsync("slot_corrupt", CancellationToken.None).GetAwaiter().GetResult();
                AssertEx.IsTrue(recovered != null, "Recovered from .bak");
                AssertEx.AreEqual("Khang", recovered.State.Player.Name, "Recovered player name intact");
                AssertEx.AreEqual(1L, recovered.State.Revision, "Recovered known-good backup revision 1");
            }
            finally { CleanupDir(dir); }
        }

        private static void Test_PresentationSave()
        {
            string dir = CreateTempSaveDir();
            try
            {
                GameCatalog cat = LoadM1Catalog();
                LocalGameGateway gw1 = new LocalGameGateway(new LifeSimulationEngine(), new AtomicJsonSaveStore(dir), cat);
                CommandResult c = gw1.ExecuteAsync(new GameCommand
                {
                    CommandId = "pr-0", SaveId = "slot_pres", Type = CommandTypes.CreateLife,
                    Payload = new Dictionary<string, string> { { "playerName", "An" }, { "seed", "888" } }
                }, CancellationToken.None).GetAwaiter().GetResult();

                gw1.SavePresentationAsync(new PresentationState { LocationId = "home", SpawnId = "inside_door", GridX = 6, GridY = 3, Version = 1 }, CancellationToken.None).GetAwaiter().GetResult();

                LocalGameGateway gw2 = new LocalGameGateway(new LifeSimulationEngine(), new AtomicJsonSaveStore(dir), cat);
                GameSnapshot loaded = gw2.LoadSaveAsync("slot_pres", CancellationToken.None).GetAwaiter().GetResult();
                AssertEx.AreEqual(c.RevisionAfter, loaded.State.Revision, "Presentation save did not bump authoritative revision");
                AssertEx.AreEqual("home", loaded.State.Presentation.LocationId, "Location persisted");
                AssertEx.AreEqual(6, loaded.State.Presentation.GridX, "GridX persisted");
            }
            finally { CleanupDir(dir); }
        }

        private static void Test_DeterminismAndDivergence()
        {
            string dir1 = CreateTempSaveDir();
            string dir2 = CreateTempSaveDir();
            string dir3 = CreateTempSaveDir();
            try
            {
                GameCatalog cat = LoadM1Catalog();
                string h1 = RunScriptedPlaythrough(dir1, cat, "77777", 0);
                string h2 = RunScriptedPlaythrough(dir2, cat, "77777", 0);
                string h3 = RunScriptedPlaythrough(dir3, cat, "77777", 1);

                AssertEx.AreEqual(h1, h2, "Same seed + same commands => identical canonical hash");
                AssertEx.AreNotEqual(h1, h3, "Different choices => meaningfully divergent canonical hash");
            }
            finally
            {
                CleanupDir(dir1);
                CleanupDir(dir2);
                CleanupDir(dir3);
            }
        }

        private static string RunScriptedPlaythrough(string dir, GameCatalog cat, string seed, int choiceOffset)
        {
            LocalGameGateway gw = new LocalGameGateway(new LifeSimulationEngine(), new AtomicJsonSaveStore(dir), cat);
            CommandResult r = gw.ExecuteAsync(new GameCommand
            {
                CommandId = "det-0", SaveId = "slot_det", Type = CommandTypes.CreateLife,
                Payload = new Dictionary<string, string> { { "playerName", "An" }, { "seed", seed } }
            }, CancellationToken.None).GetAwaiter().GetResult();

            for (int q = 1; q <= 4; q++)
            {
                r = gw.ExecuteAsync(new GameCommand
                {
                    CommandId = "det-act-" + q, SaveId = "slot_det", ExpectedRevision = r.RevisionAfter,
                    Type = CommandTypes.PerformActivity,
                    Payload = new Dictionary<string, string> { { "activityId", choiceOffset == 0 ? "act_read_book_home" : "act_park_community" } }
                }, CancellationToken.None).GetAwaiter().GetResult();

                r = gw.ExecuteAsync(new GameCommand
                {
                    CommandId = "det-q-" + q, SaveId = "slot_det", ExpectedRevision = r.RevisionAfter,
                    Type = CommandTypes.AdvanceQuarter
                }, CancellationToken.None).GetAwaiter().GetResult();

                EventOccurrence ev = r.Snapshot.State.GetPendingOccurrence();
                if (ev != null)
                {
                    int idx = Math.Min(choiceOffset, ev.ChoicesSnapshot.Count - 1);
                    if (!ev.ChoicesSnapshot[idx].IsAvailable) idx = ev.ChoicesSnapshot.Count - 1;
                    r = gw.ExecuteAsync(new GameCommand
                    {
                        CommandId = "det-res-" + q, SaveId = "slot_det", ExpectedRevision = r.RevisionAfter,
                        Type = CommandTypes.ResolveEvent,
                        Payload = new Dictionary<string, string> { { "occurrenceId", ev.OccurrenceId }, { "choiceId", ev.ChoicesSnapshot[idx].Id } }
                    }, CancellationToken.None).GetAwaiter().GetResult();
                }
            }
            return r.Snapshot.CanonicalHash;
        }

        private static void Test_MapAndAStar()
        {
            IsometricGridMap neighborhood = IsometricGridMap.CreatePilotNeighborhood();
            List<string> unreachable;
            bool allConnected = MapConnectivityValidator.AreAllPortalsConnected(neighborhood, neighborhood.Spawns["home_door"], out unreachable);
            AssertEx.IsTrue(allConnected, "All 6 neighborhood portals reachable via BFS. Unreachable: " + string.Join(",", unreachable.ToArray()));

            List<GridCoord> path = AStarPathfinder.FindPath(neighborhood, neighborhood.Spawns["home_door"], neighborhood.Spawns["school_entry"], false);
            AssertEx.IsTrue(path.Count > 10, "Valid A* path from Home to School");
            for (int i = 0; i < path.Count; i++)
            {
                AssertEx.IsTrue(neighborhood.IsWalkable(path[i]), "Path cell must be walkable: " + path[i]);
            }

            // Tap inside blocked building footprint -> nearest walkable fallback works
            List<GridCoord> fallbackPath = AStarPathfinder.FindPath(neighborhood, neighborhood.Spawns["home_door"], new GridCoord(5, 24), true);
            AssertEx.IsTrue(fallbackPath.Count > 0 && neighborhood.IsWalkable(fallbackPath[fallbackPath.Count - 1]), "Nearest walkable fallback works");

            // Verify ZERO walk-through across all 6 building footprints (exact 4x4 blocked tiles)
            AssertEx.AreEqual(6, neighborhood.Buildings.Count, "Neighborhood has 6 buildings");
            for (int b = 0; b < neighborhood.Buildings.Count; b++)
            {
                MapBuildingPlacement bp = neighborhood.Buildings[b];
                for (int y = bp.OriginY; y < bp.OriginY + bp.Height; y++)
                {
                    for (int x = bp.OriginX; x < bp.OriginX + bp.Width; x++)
                    {
                        AssertEx.IsTrue(!neighborhood.IsWalkable(x, y), "Building tile must be blocked: " + bp.LocationId + "@" + x + "," + y);
                    }
                }
            }

            // Validate ALL 8 City Districts & Enterable Building Interiors (zero walk-through + 100% portal connectivity)
            string[] allMaps = new string[]
            {
                "neighborhood", "campus", "downtown",
                "home", "school_interior", "library_interior", "shop_interior", "workplace_interior"
            };
            for (int m = 0; m < allMaps.Length; m++)
            {
                IsometricGridMap gm = IsometricGridMap.CreateById(allMaps[m]);
                GridCoord origin = new GridCoord(gm.Width / 2, gm.Height / 2);
                foreach (KeyValuePair<string, GridCoord> sp in gm.Spawns)
                {
                    if (gm.IsWalkable(sp.Value)) { origin = sp.Value; break; }
                }
                List<string> unreach;
                bool ok = MapConnectivityValidator.AreAllPortalsConnected(gm, origin, out unreach);
                AssertEx.IsTrue(ok, "Map " + allMaps[m] + " connected & zero walk-through. Errors: " + string.Join(",", unreach.ToArray()));
            }
        }

        private static void Test_M2_EducationCareerBiography()
        {
            string dir = CreateTempSaveDir();
            try
            {
                LocalGameGateway gw = new LocalGameGateway(new LifeSimulationEngine(), new AtomicJsonSaveStore(dir), LoadM1Catalog());
                CommandResult r = gw.ExecuteAsync(new GameCommand
                {
                    CommandId = "m2-0", SaveId = "slot_m2", Type = CommandTypes.CreateLife,
                    Payload = new Dictionary<string, string> { { "playerName", "Quang Minh" }, { "seed", "2030" }, { "startAgeYears", "18" } }
                }, CancellationToken.None).GetAwaiter().GetResult();
                AssertEx.IsTrue(r.Success, "CreateLife at age 18");

                // Choose self_study education path (costs 200k <= 300k starting cash)
                r = gw.ExecuteAsync(new GameCommand
                {
                    CommandId = "m2-edu", SaveId = "slot_m2", ExpectedRevision = r.RevisionAfter,
                    Type = CommandTypes.ChooseEducation,
                    Payload = new Dictionary<string, string> { { "educationId", "self_study" } }
                }, CancellationToken.None).GetAwaiter().GetResult();
                AssertEx.IsTrue(r.Success, "ChooseEducation self_study succeeded");
                AssertEx.AreEqual("self_study", r.Snapshot.State.Player.EducationStatus, "Education updated");

                // Apply for a job in service track
                r = gw.ExecuteAsync(new GameCommand
                {
                    CommandId = "m2-job", SaveId = "slot_m2", ExpectedRevision = r.RevisionAfter,
                    Type = CommandTypes.ApplyForJob,
                    Payload = new Dictionary<string, string> { { "careerId", "service" } }
                }, CancellationToken.None).GetAwaiter().GetResult();
                AssertEx.IsTrue(r.Success, "ApplyForJob executed cleanly");

                string bio = LifeBiographyBuilder.BuildBiography(r.Snapshot.State);
                AssertEx.IsTrue(bio.Contains("QUANG MINH") && bio.Contains("Học vấn"), "Biography built from real state");
            }
            finally { CleanupDir(dir); }
        }

        private static void Test_M4_ShopAndProjects()
        {
            string dir = CreateTempSaveDir();
            try
            {
                LocalGameGateway gw = new LocalGameGateway(new LifeSimulationEngine(), new AtomicJsonSaveStore(dir), LoadM1Catalog());
                CommandResult r = gw.ExecuteAsync(new GameCommand
                {
                    CommandId = "m4-0", SaveId = "slot_m4", Type = CommandTypes.CreateLife,
                    Payload = new Dictionary<string, string> { { "playerName", "Lan Anh" }, { "seed", "4040" }, { "startAgeYears", "16" } }
                }, CancellationToken.None).GetAwaiter().GetResult();
                AssertEx.IsTrue(r.Success, "CreateLife age 16");

                // Buy item_notebook_set (80,000 VND)
                long cashBefore = r.Snapshot.State.Player.CashVnd;
                r = gw.ExecuteAsync(new GameCommand
                {
                    CommandId = "m4-buy1", SaveId = "slot_m4", ExpectedRevision = r.RevisionAfter,
                    Type = CommandTypes.PurchaseItem,
                    Payload = new Dictionary<string, string> { { "itemId", "item_notebook_set" } }
                }, CancellationToken.None).GetAwaiter().GetResult();
                AssertEx.IsTrue(r.Success, "PurchaseItem item_notebook_set succeeded");
                AssertEx.AreEqual(cashBefore - 80000L, r.Snapshot.State.Player.CashVnd, "Cash deducted accurately");
                AssertEx.IsTrue(r.Snapshot.State.Player.HasFlag("owned_item_notebook_set"), "Item ownership flag set");
                AssertEx.AreEqual(40000L, r.Snapshot.State.Player.AssetValueVnd, "Asset value credited");

                // Duplicate purchase rejected
                CommandResult dup = gw.ExecuteAsync(new GameCommand
                {
                    CommandId = "m4-buy1-dup", SaveId = "slot_m4", ExpectedRevision = r.RevisionAfter,
                    Type = CommandTypes.PurchaseItem,
                    Payload = new Dictionary<string, string> { { "itemId", "item_notebook_set" } }
                }, CancellationToken.None).GetAwaiter().GetResult();
                AssertEx.IsTrue(!dup.Success, "Duplicate shop item purchase rejected");

                // Start multi-quarter personal project proj_zine (100k start, 3 steps, 450k reward)
                r = gw.ExecuteAsync(new GameCommand
                {
                    CommandId = "m4-ps", SaveId = "slot_m4", ExpectedRevision = r.RevisionAfter,
                    Type = CommandTypes.StartProject,
                    Payload = new Dictionary<string, string> { { "projectId", "proj_zine" } }
                }, CancellationToken.None).GetAwaiter().GetResult();
                AssertEx.IsTrue(r.Success, "StartProject proj_zine succeeded");
                AssertEx.AreEqual(1, r.Snapshot.State.Player.FindProject("proj_zine").CurrentStep, "Project step 1/3");

                // Work step 2 & step 3 -> completes project & grants reward + achievement!
                r = gw.ExecuteAsync(new GameCommand
                {
                    CommandId = "m4-pw2", SaveId = "slot_m4", ExpectedRevision = r.RevisionAfter,
                    Type = CommandTypes.WorkOnProject,
                    Payload = new Dictionary<string, string> { { "projectId", "proj_zine" } }
                }, CancellationToken.None).GetAwaiter().GetResult();
                AssertEx.IsTrue(r.Success, "WorkOnProject step 2/3");

                long cashBeforeFinish = r.Snapshot.State.Player.CashVnd;
                r = gw.ExecuteAsync(new GameCommand
                {
                    CommandId = "m4-pw3", SaveId = "slot_m4", ExpectedRevision = r.RevisionAfter,
                    Type = CommandTypes.WorkOnProject,
                    Payload = new Dictionary<string, string> { { "projectId", "proj_zine" } }
                }, CancellationToken.None).GetAwaiter().GetResult();
                AssertEx.IsTrue(r.Success, "WorkOnProject step 3/3 completed");
                AssertEx.IsTrue(r.Snapshot.State.Player.FindProject("proj_zine").IsCompleted, "Project marked completed");
                AssertEx.AreEqual(cashBeforeFinish + 450000L, r.Snapshot.State.Player.CashVnd, "Project reward credited");
                AssertEx.IsTrue(r.Snapshot.State.Player.Achievements.Contains("project_creator"), "Achievement project_creator unlocked");
            }
            finally { CleanupDir(dir); }
        }

        private static void Test_M5_BranchAndAchievements()
        {
            string dir = CreateTempSaveDir();
            try
            {
                LocalGameGateway gw = new LocalGameGateway(new LifeSimulationEngine(), new AtomicJsonSaveStore(dir), LoadM1Catalog());
                CommandResult r = gw.ExecuteAsync(new GameCommand
                {
                    CommandId = "m5-0", SaveId = "slot_root", Type = CommandTypes.CreateLife,
                    Payload = new Dictionary<string, string> { { "playerName", "Hoàng Nam" }, { "seed", "5050" } }
                }, CancellationToken.None).GetAwaiter().GetResult();

                // Advance 4 quarters -> unlocks 'first_steps' achievement
                for (int q = 1; q <= 4; q++)
                {
                    r = gw.ExecuteAsync(new GameCommand
                    {
                        CommandId = "m5-q" + q, SaveId = "slot_root", ExpectedRevision = r.RevisionAfter,
                        Type = CommandTypes.AdvanceQuarter
                    }, CancellationToken.None).GetAwaiter().GetResult();
                    EventOccurrence pending = r.Snapshot.State.GetPendingOccurrence();
                    if (pending != null)
                    {
                        r = gw.ExecuteAsync(new GameCommand
                        {
                            CommandId = "m5-e" + q, SaveId = "slot_root", ExpectedRevision = r.RevisionAfter,
                            Type = CommandTypes.ResolveEvent,
                            Payload = new Dictionary<string, string> { { "occurrenceId", pending.OccurrenceId }, { "choiceId", pending.ChoicesSnapshot[0].Id } }
                        }, CancellationToken.None).GetAwaiter().GetResult();
                    }
                }
                AssertEx.IsTrue(r.Snapshot.State.Player.Achievements.Contains("first_steps"), "Achievement first_steps unlocked after 4 quarters");
                string rootHashBeforeBranch = r.Snapshot.CanonicalHash;

                // Create alternate timeline branch -> original save stays untouched!
                CommandResult br = gw.ExecuteAsync(new GameCommand
                {
                    CommandId = "m5-br1", SaveId = "slot_root", ExpectedRevision = r.RevisionAfter,
                    Type = CommandTypes.CreateBranch,
                    Payload = new Dictionary<string, string> { { "branchSaveId", "slot_branch_alt" }, { "branchLabel", "Rẽ nhánh thử nghiệm" } }
                }, CancellationToken.None).GetAwaiter().GetResult();
                AssertEx.IsTrue(br.Success, "CreateBranch succeeded");
                AssertEx.AreEqual("slot_branch_alt", br.Snapshot.State.SaveId, "Branch saveId assigned");
                AssertEx.AreEqual("slot_root", br.Snapshot.State.ParentSaveId, "ParentSaveId recorded");

                // Load original save and verify it is completely untouched
                GameSnapshot rootReload = gw.LoadSaveAsync("slot_root", CancellationToken.None).GetAwaiter().GetResult();
                AssertEx.AreEqual(rootHashBeforeBranch, rootReload.CanonicalHash, "Original timeline untouched after branching");

                List<SaveSlotSummary> slots = gw.ListSavesAsync(CancellationToken.None).GetAwaiter().GetResult();
                AssertEx.AreEqual(2, slots.Count, "Both root and branch saves exist on disk");
            }
            finally { CleanupDir(dir); }
        }

        private static void Test_M6_BackupAndMigration()
        {
            string dir = CreateTempSaveDir();
            string exportDir = CreateTempSaveDir();
            try
            {
                AtomicJsonSaveStore store = new AtomicJsonSaveStore(dir);
                LocalGameGateway gw = new LocalGameGateway(new LifeSimulationEngine(), store, LoadM1Catalog());
                CommandResult r = gw.ExecuteAsync(new GameCommand
                {
                    CommandId = "m6-0", SaveId = "slot_orig", Type = CommandTypes.CreateLife,
                    Payload = new Dictionary<string, string> { { "playerName", "Minh An" }, { "seed", "6060" } }
                }, CancellationToken.None).GetAwaiter().GetResult();
                AssertEx.IsTrue(r.Success, "CreateLife for backup test");

                // Export backup -> verify file exists & imports into a NEW save slot cleanly
                string backupFile = SaveBackupService.ExportSaveAsync(store, "slot_orig", exportDir, CancellationToken.None).GetAwaiter().GetResult();
                AssertEx.IsTrue(File.Exists(backupFile), "Backup file created");

                SaveSlotSummary imported = SaveBackupService.ImportBackupAsNewSlotAsync(store, backupFile, "slot_restored", CancellationToken.None).GetAwaiter().GetResult();
                AssertEx.AreEqual("slot_restored", imported.SaveId, "Imported into new slot");
                AssertEx.AreEqual("Minh An", imported.PlayerName, "Player name preserved");

                // Test v1 -> v2 schema migration (simulate older M1/M2 JSON without projects array and schemaVersion=1)
                SaveEnvelope oldEnv = store.LoadAsync("slot_orig", CancellationToken.None).GetAwaiter().GetResult();
                oldEnv.State.SchemaVersion = 1;
                string v1Json = GameStateSerializer.SerializeEnvelope(oldEnv);
                SaveEnvelope migrated = GameStateSerializer.DeserializeEnvelope(v1Json);
                AssertEx.AreEqual(GameState.CurrentSchemaVersion, migrated.State.SchemaVersion, "Schema migrated from v1 to v2 cleanly");
                AssertEx.IsTrue(migrated.State.Player.Projects != null, "Projects list initialized on migrated save");
            }
            finally
            {
                CleanupDir(dir);
                CleanupDir(exportDir);
            }
        }

        private static void Test_Stress1000Lives()
        {
            GameCatalog cat = LoadM1Catalog();
            LifeSimulationEngine sim = new LifeSimulationEngine();
            Stopwatch sw = Stopwatch.StartNew();

            long totalQuarters = 0L;
            long totalEventsResolved = 0L;
            long totalCausalEdges = 0L;
            long totalAchievements = 0L;
            HashSet<string> uniqueTemplatesHit = new HashSet<string>(StringComparer.Ordinal);

            const int TotalLives = 1000;
            for (int life = 1; life <= TotalLives; life++)
            {
                Pcg32Rng policyRng = new Pcg32Rng((ulong)(10000 + life), 7UL);
                DomainResult res = sim.Apply(null, new GameCommand
                {
                    CommandId = "s-" + life + "-0",
                    SaveId = "sim-" + life,
                    Type = CommandTypes.CreateLife,
                    Payload = new Dictionary<string, string> { { "playerName", "Tester" + life }, { "seed", (1000 + life).ToString(CultureInfo.InvariantCulture) } }
                }, cat);
                AssertEx.IsTrue(res.Success, "CreateLife in stress life " + life);
                GameState st = res.NextState;

                int step = 0;
                while (!st.IsLifeCompleted && st.World.CurrentTick < 320)
                {
                    step++;
                    if (policyRng.NextInt(0, 3) == 0 && st.Player.ApCurrent > 0)
                    {
                        ActivityTemplate act = cat.Activities[policyRng.NextInt(0, cat.Activities.Count)];
                        DomainResult actRes = sim.Apply(st, new GameCommand
                        {
                            CommandId = "s-" + life + "-a-" + step, SaveId = st.SaveId, ExpectedRevision = st.Revision,
                            Type = CommandTypes.PerformActivity,
                            Payload = new Dictionary<string, string> { { "activityId", act.Id } }
                        }, cat);
                        if (actRes.Success) st = actRes.NextState;
                    }

                    DomainResult adv = sim.Apply(st, new GameCommand
                    {
                        CommandId = "s-" + life + "-q-" + step, SaveId = st.SaveId, ExpectedRevision = st.Revision,
                        Type = CommandTypes.AdvanceQuarter
                    }, cat);
                    AssertEx.IsTrue(adv.Success, "AdvanceQuarter failed in life " + life + " tick " + st.World.CurrentTick + ": " + (adv.Error != null ? adv.Error.Message : ""));
                    st = adv.NextState;
                    totalQuarters++;

                    EventOccurrence pending = st.GetPendingOccurrence();
                    if (pending != null)
                    {
                        uniqueTemplatesHit.Add(pending.TemplateId);
                        List<EventChoiceSnapshot> avail = new List<EventChoiceSnapshot>();
                        for (int c = 0; c < pending.ChoicesSnapshot.Count; c++)
                        {
                            if (pending.ChoicesSnapshot[c].IsAvailable) avail.Add(pending.ChoicesSnapshot[c]);
                        }
                        AssertEx.IsTrue(avail.Count > 0, "Deadlock: no available choices for " + pending.TemplateId);
                        EventChoiceSnapshot picked = avail[policyRng.NextInt(0, avail.Count)];
                        DomainResult resolved = sim.Apply(st, new GameCommand
                        {
                            CommandId = "s-" + life + "-e-" + step, SaveId = st.SaveId, ExpectedRevision = st.Revision,
                            Type = CommandTypes.ResolveEvent,
                            Payload = new Dictionary<string, string> { { "occurrenceId", pending.OccurrenceId }, { "choiceId", picked.Id } }
                        }, cat);
                        AssertEx.IsTrue(resolved.Success, "ResolveEvent failed: " + (resolved.Error != null ? resolved.Error.Message : ""));
                        st = resolved.NextState;
                        totalEventsResolved++;
                    }

                    AssertEx.IsTrue(st.Player.CashVnd >= 0L, "Cash never negative");
                    for (int sIdx = 0; sIdx < StatNames.All.Length; sIdx++)
                    {
                        int v = st.Player.GetStat(StatNames.All[sIdx]);
                        AssertEx.IsTrue(v >= 0 && v <= 100, "Stat in bounds [0,100]: " + StatNames.All[sIdx] + "=" + v);
                    }
                }

                AssertEx.IsTrue(st.IsLifeCompleted, "Stress life " + life + " reached age 80 summary");
                totalCausalEdges += st.CausalEdges.Count;
                totalAchievements += st.Player.Achievements.Count;
            }

            sw.Stop();
            string evidenceDir = Path.Combine(Directory.GetCurrentDirectory(), "docs", "evidence", "M3");
            if (!Directory.Exists(evidenceDir)) Directory.CreateDirectory(evidenceDir);
            string report = string.Format(
                CultureInfo.InvariantCulture,
                "LIFE Offline 1.0 — 1,000-Life Headless Stress Benchmark\n" +
                "Timestamp UTC : {0}\n" +
                "Lives Simulated: {1} (Ages 6 -> 80)\n" +
                "Total Quarters : {2:N0}\n" +
                "Events Resolved: {3:N0} ({4}/{5} unique templates reached)\n" +
                "Causal Links   : {6:N0} (Butterfly Effect edges)\n" +
                "Achievements   : {7:N0} unlocked across 1,000 lives\n" +
                "Elapsed Time   : {8:N0} ms ({9:F2} ms/life)\n" +
                "Invariants     : 0 negative cash, 0 out-of-bounds stats, 0 deadlocks\n" +
                "Result         : PASS\n",
                DateTime.UtcNow.ToString("o"),
                TotalLives, totalQuarters, totalEventsResolved, uniqueTemplatesHit.Count, cat.Events.Count,
                totalCausalEdges, totalAchievements, sw.ElapsedMilliseconds, (double)sw.ElapsedMilliseconds / TotalLives);
            File.WriteAllText(Path.Combine(evidenceDir, "benchmark-1000-lives.txt"), report, Encoding.UTF8);
            Console.WriteLine("    " + report.Replace("\n", "\n    ").TrimEnd());
        }

        private static void WriteJUnitXml(string path, List<TestCaseResult> results, int passed, int failed)
        {
            XmlWriterSettings settings = new XmlWriterSettings { Indent = true, Encoding = new UTF8Encoding(false) };
            using (XmlWriter xw = XmlWriter.Create(path, settings))
            {
                xw.WriteStartDocument();
                xw.WriteStartElement("testsuite");
                xw.WriteAttributeString("name", "Life.Domain.StandaloneTests");
                xw.WriteAttributeString("tests", results.Count.ToString(CultureInfo.InvariantCulture));
                xw.WriteAttributeString("failures", failed.ToString(CultureInfo.InvariantCulture));
                xw.WriteAttributeString("timestamp", DateTime.UtcNow.ToString("o"));

                for (int i = 0; i < results.Count; i++)
                {
                    TestCaseResult tr = results[i];
                    xw.WriteStartElement("testcase");
                    xw.WriteAttributeString("classname", "Life.Domain.Tests");
                    xw.WriteAttributeString("name", tr.Name);
                    xw.WriteAttributeString("time", (tr.ElapsedMs / 1000.0).ToString("F3", CultureInfo.InvariantCulture));
                    if (!tr.Passed)
                    {
                        xw.WriteStartElement("failure");
                        xw.WriteAttributeString("message", tr.FailureMessage ?? "Failed");
                        xw.WriteEndElement();
                    }
                    xw.WriteEndElement();
                }

                xw.WriteEndElement();
                xw.WriteEndDocument();
            }
        }
    }
}
