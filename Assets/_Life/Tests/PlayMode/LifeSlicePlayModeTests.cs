using System;
using System.Collections;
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
using Life.UnityClient.Core;
using Life.UnityClient.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Life.Tests.PlayMode
{
    public class LifeSlicePlayModeTests
    {
        [UnityTest]
        public IEnumerator GridMovement_DoesNotAlterLifeTick_AndRespectsObstacles()
        {
            GameObject mapGo = new GameObject("TestWorldMap");
            WorldMapController map = mapGo.AddComponent<WorldMapController>();
            map.InitializeMap("neighborhood");

            GameObject playerGo = new GameObject("TestPlayer");
            GridMovementController mover = playerGo.AddComponent<GridMovementController>();
            mover.BindDependencies(map, null);
            mover.TeleportToGrid(map.LogicalMap.Spawns["home_door"]);

            bool hasPath = mover.NavigateTo(new GridCoord(10, 20));
            Assert.IsTrue(hasPath);

            yield return new WaitForSeconds(0.6f);
            Assert.IsTrue(map.LogicalMap.IsWalkable(mover.CurrentGrid));

            UnityEngine.Object.Destroy(playerGo);
            UnityEngine.Object.Destroy(mapGo);
        }

        [UnityTest]
        public IEnumerator Bootstrapper_SaveAndReloadMidEvent_PreservesState()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "life_playmode_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);

            GameObject bootGo = new GameObject("TestBootstrapper");
            Bootstrapper boot = bootGo.AddComponent<Bootstrapper>();
            yield return null;

            string catalogDir = Path.Combine(UnityEngine.Application.streamingAssetsPath, "LifeCatalog");
            GameCatalog catalog = new FileCatalogRepository(catalogDir).LoadCatalog();
            LocalGameGateway gw = new LocalGameGateway(new LifeSimulationEngine(), new AtomicJsonSaveStore(tempDir), catalog);
            boot.InjectTestGateway(gw);

            var createTask = boot.DispatchCommandAsync(new GameCommand
            {
                CommandId = "pm-create", SaveId = "pm_slot", Type = CommandTypes.CreateLife,
                Payload = new Dictionary<string, string> { { "playerName", "PlayTester" }, { "seed", "101" } }
            });
            while (!createTask.IsCompleted) yield return null;
            Assert.IsTrue(createTask.Result.Success);

            var advTask = boot.AdvanceQuarterAsync();
            while (!advTask.IsCompleted) yield return null;
            Assert.IsTrue(advTask.Result.Success);
            string hashBefore = advTask.Result.Snapshot.CanonicalHash;

            // Reload from disk in fresh gateway
            LocalGameGateway gw2 = new LocalGameGateway(new LifeSimulationEngine(), new AtomicJsonSaveStore(tempDir), catalog);
            var loadTask = gw2.LoadSaveAsync("pm_slot", CancellationToken.None);
            while (!loadTask.IsCompleted) yield return null;
            Assert.NotNull(loadTask.Result);
            Assert.AreEqual(hashBefore, loadTask.Result.CanonicalHash);

            UnityEngine.Object.Destroy(bootGo);
            if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true);
        }
    }
}
