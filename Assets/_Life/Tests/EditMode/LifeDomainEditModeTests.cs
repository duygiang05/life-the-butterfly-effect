using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using Life.Application;
using Life.Domain.Commands;
using Life.Domain.Events;
using Life.Domain.Model;
using Life.Domain.Simulation;
using Life.Domain.World;
using Life.Infrastructure.Catalog;
using Life.Infrastructure.Persistence;
using NUnit.Framework;

namespace Life.Tests.EditMode
{
    public class LifeDomainEditModeTests
    {
        private GameCatalog LoadCatalog()
        {
            string dir = Path.Combine(UnityEngine.Application.streamingAssetsPath, "LifeCatalog");
            return new FileCatalogRepository(dir).LoadCatalog();
        }

        [Test]
        public void Pcg32_MatchesGoldenVector()
        {
            Pcg32Rng rng = new Pcg32Rng(42UL, 54UL);
            Assert.AreEqual(2707161783u, rng.NextUInt32());
        }

        [Test]
        public void OfflineV1Catalog_IsValidAndComplete()
        {
            GameCatalog catalog = LoadCatalog();
            CatalogValidationResult result = CatalogValidator.Validate(catalog);
            Assert.IsTrue(result.IsValid, result.Errors.Count > 0 ? result.Errors[0].ToString() : "");
            Assert.AreEqual(255, catalog.Events.Count);
            Assert.AreEqual(12, catalog.Npcs.Count);
        }

        [Test]
        public void ButterflyEffect_HelpFriend_CreatesMemoryDelayedEffectAndCausalLink()
        {
            string dir = Path.Combine(Path.GetTempPath(), "life_unity_edit_" + Guid.NewGuid().ToString("N"));
            try
            {
                LocalGameGateway gw = new LocalGameGateway(new LifeSimulationEngine(), new AtomicJsonSaveStore(dir), LoadCatalog());
                CommandResult r = gw.ExecuteAsync(new GameCommand
                {
                    CommandId = "e-0", SaveId = "slot_bf", Type = CommandTypes.CreateLife,
                    Payload = new Dictionary<string, string> { { "playerName", "An" }, { "seed", "2026" } }
                }, CancellationToken.None).GetAwaiter().GetResult();

                r = gw.ExecuteAsync(new GameCommand
                {
                    CommandId = "e-q1", SaveId = "slot_bf", ExpectedRevision = r.RevisionAfter, Type = CommandTypes.AdvanceQuarter
                }, CancellationToken.None).GetAwaiter().GetResult();
                EventOccurrence first = r.Snapshot.State.GetPendingOccurrence();
                Assert.NotNull(first);
                Assert.AreEqual("education.help_friend.v1", first.TemplateId);

                r = gw.ExecuteAsync(new GameCommand
                {
                    CommandId = "e-r1", SaveId = "slot_bf", ExpectedRevision = r.RevisionAfter, Type = CommandTypes.ResolveEvent,
                    Payload = new Dictionary<string, string> { { "occurrenceId", first.OccurrenceId }, { "choiceId", "help" } }
                }, CancellationToken.None).GetAwaiter().GetResult();

                r = gw.ExecuteAsync(new GameCommand { CommandId = "e-q2", SaveId = "slot_bf", ExpectedRevision = r.RevisionAfter, Type = CommandTypes.AdvanceQuarter }, CancellationToken.None).GetAwaiter().GetResult();
                EventOccurrence q2 = r.Snapshot.State.GetPendingOccurrence();
                if (q2 != null)
                {
                    r = gw.ExecuteAsync(new GameCommand
                    {
                        CommandId = "e-r2", SaveId = "slot_bf", ExpectedRevision = r.RevisionAfter, Type = CommandTypes.ResolveEvent,
                        Payload = new Dictionary<string, string> { { "occurrenceId", q2.OccurrenceId }, { "choiceId", q2.ChoicesSnapshot[0].Id } }
                    }, CancellationToken.None).GetAwaiter().GetResult();
                }

                r = gw.ExecuteAsync(new GameCommand { CommandId = "e-q3", SaveId = "slot_bf", ExpectedRevision = r.RevisionAfter, Type = CommandTypes.AdvanceQuarter }, CancellationToken.None).GetAwaiter().GetResult();
                EventOccurrence payoff = r.Snapshot.State.GetPendingOccurrence();
                Assert.NotNull(payoff);
                Assert.AreEqual("butterfly.study_followup.v1", payoff.TemplateId);
                Assert.IsTrue(payoff.CauseIds.Contains(first.OccurrenceId));
            }
            finally
            {
                if (Directory.Exists(dir)) Directory.Delete(dir, true);
            }
        }

        [Test]
        public void PilotNeighborhood_And_Home_BfsConnectedAndAStarValid()
        {
            IsometricGridMap n = IsometricGridMap.CreatePilotNeighborhood();
            List<string> unreachable;
            Assert.IsTrue(MapConnectivityValidator.AreAllPortalsConnected(n, n.Spawns["home_door"], out unreachable));

            List<GridCoord> path = AStarPathfinder.FindPath(n, n.Spawns["home_door"], n.Spawns["library_entry"], false);
            Assert.Greater(path.Count, 5);
            for (int i = 0; i < path.Count; i++) Assert.IsTrue(n.IsWalkable(path[i]));
        }
    }
}
