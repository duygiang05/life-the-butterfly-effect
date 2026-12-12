using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Life.Domain.Commands;
using Life.Domain.Events;
using Life.Domain.Model;
using Life.Domain.Simulation;

namespace Life.Application
{
    /// <summary>
    /// Local offline-first gateway implementing the GDD Section 14.2 atomic commit & idempotency protocol.
    /// </summary>
    public sealed class LocalGameGateway : IGameGateway
    {
        private readonly ILifeSimulation _simulation;
        private readonly ISaveStore _saveStore;
        private readonly GameCatalog _catalog;
        private readonly SemaphoreSlim _commandLock = new SemaphoreSlim(1, 1);

        private SaveEnvelope _activeEnvelope;

        public string ActiveSaveId
        {
            get { return _activeEnvelope != null && _activeEnvelope.State != null ? _activeEnvelope.State.SaveId : null; }
        }

        public GameCatalog Catalog { get { return _catalog; } }

        public LocalGameGateway(ILifeSimulation simulation, ISaveStore saveStore, GameCatalog catalog)
        {
            if (simulation == null) throw new ArgumentNullException("simulation");
            if (saveStore == null) throw new ArgumentNullException("saveStore");
            if (catalog == null) throw new ArgumentNullException("catalog");

            CatalogValidationResult validation = CatalogValidator.Validate(catalog);
            if (!validation.IsValid)
            {
                throw new InvalidOperationException("Invalid game catalog: " + validation.Errors[0].ToString());
            }

            _simulation = simulation;
            _saveStore = saveStore;
            _catalog = catalog;
        }

        public Task<List<SaveSlotSummary>> ListSavesAsync(CancellationToken ct)
        {
            return _saveStore.ListSlotsAsync(ct);
        }

        public async Task<GameSnapshot> LoadSaveAsync(string saveId, CancellationToken ct)
        {
            await _commandLock.WaitAsync(ct);
            try
            {
                SaveEnvelope env = await _saveStore.LoadAsync(saveId, ct);
                if (env == null || env.State == null)
                {
                    return null;
                }
                SyncMissingCatalogNpcs(env.State);
                _activeEnvelope = env;
                return new GameSnapshot(_activeEnvelope.State);
            }
            finally
            {
                _commandLock.Release();
            }
        }

        private void SyncMissingCatalogNpcs(GameState state)
        {
            if (state == null || _catalog == null || _catalog.Npcs == null) return;
            for (int i = 0; i < _catalog.Npcs.Count; i++)
            {
                NpcBlueprint bp = _catalog.Npcs[i];
                if (state.FindNpc(bp.Id) != null) continue;
                int ageOffsetQuarters = Math.Max(0, state.Player.AgeQuarters - AgeHelper.StartAgeQuarters);
                NpcState npc = new NpcState
                {
                    Id = bp.Id,
                    Name = bp.Name,
                    Role = bp.Role,
                    AgeQuarters = (bp.InitialAgeYears * AgeHelper.QuartersPerYear) + ageOffsetQuarters,
                    HomeLocationId = bp.HomeLocationId,
                    CurrentLocationId = bp.HomeLocationId,
                    Occupation = bp.Occupation,
                    CurrentGoal = bp.InitialGoal,
                    Knowledge = bp.Knowledge,
                    CareerSkill = bp.CareerSkill,
                    Social = bp.Social,
                    Energy = 80,
                    Curiosity = bp.Curiosity,
                    Persistence = bp.Persistence,
                    LastActionSummary = bp.Name + " đang sinh sống tại " + state.World.RegionName + ".",
                    LastUpdatedTick = state.World.CurrentTick,
                    IsActive = true
                };
                state.Npcs.Add(npc);
                state.Relationships.Add(new RelationshipEdge
                {
                    SourceId = state.Player.Id, TargetId = npc.Id,
                    RelationshipType = bp.RelationshipType, Closeness = bp.InitialCloseness,
                    Trust = bp.InitialTrust, LastInteractionTick = state.World.CurrentTick
                });
                state.Relationships.Add(new RelationshipEdge
                {
                    SourceId = npc.Id, TargetId = state.Player.Id,
                    RelationshipType = bp.RelationshipType, Closeness = bp.InitialCloseness,
                    Trust = bp.InitialTrust, LastInteractionTick = state.World.CurrentTick
                });
            }
        }

        public async Task<GameSnapshot> GetSnapshotAsync(CancellationToken ct)
        {
            await _commandLock.WaitAsync(ct);
            try
            {
                if (_activeEnvelope == null || _activeEnvelope.State == null) return null;
                return new GameSnapshot(_activeEnvelope.State);
            }
            finally
            {
                _commandLock.Release();
            }
        }

        public async Task<CommandResult> ExecuteAsync(GameCommand command, CancellationToken ct)
        {
            if (command == null || string.IsNullOrEmpty(command.CommandId) || string.IsNullOrEmpty(command.Type))
            {
                return CommandResult.Fail(string.Empty, ErrorCodes.InvalidCommand, "Lệnh không hợp lệ.", false, 0);
            }

            await _commandLock.WaitAsync(ct);
            try
            {
                bool isCreate = string.Equals(command.Type, CommandTypes.CreateLife, StringComparison.Ordinal);
                bool isBranch = string.Equals(command.Type, CommandTypes.CreateBranch, StringComparison.Ordinal);
                string requestHash = command.ComputeRequestHash();

                SaveEnvelope currentEnv = null;
                if (!isCreate)
                {
                    string targetSaveId = !string.IsNullOrEmpty(command.SaveId) ? command.SaveId : ActiveSaveId;
                    if (string.IsNullOrEmpty(targetSaveId))
                    {
                        return CommandResult.Fail(command.CommandId, ErrorCodes.NotFound, "Chưa chọn save slot.", false, 0);
                    }

                    if (_activeEnvelope != null && _activeEnvelope.State != null &&
                        string.Equals(_activeEnvelope.State.SaveId, targetSaveId, StringComparison.Ordinal))
                    {
                        currentEnv = _activeEnvelope;
                    }
                    else
                    {
                        currentEnv = await _saveStore.LoadAsync(targetSaveId, ct);
                        _activeEnvelope = currentEnv;
                    }

                    if (currentEnv == null || currentEnv.State == null)
                    {
                        return CommandResult.Fail(command.CommandId, ErrorCodes.NotFound, "Không tìm thấy save: " + targetSaveId, false, 0);
                    }

                    // 1. Idempotency check against committed receipts
                    CommandReceipt existingReceipt = currentEnv.FindReceipt(command.CommandId);
                    if (existingReceipt != null)
                    {
                        if (string.Equals(existingReceipt.RequestHash, requestHash, StringComparison.Ordinal))
                        {
                            return CommandResult.Ok(command.CommandId, currentEnv.State, existingReceipt.EffectSummaries, true);
                        }
                        return CommandResult.Fail(
                            command.CommandId,
                            ErrorCodes.DuplicateCommandMismatch,
                            "CommandId bị trùng nhưng nội dung lệnh khác nhau.",
                            false,
                            currentEnv.State.Revision);
                    }
                }
                else
                {
                    // Check if CreateLife command already committed for this saveId
                    if (!string.IsNullOrEmpty(command.SaveId))
                    {
                        SaveEnvelope existing = await _saveStore.LoadAsync(command.SaveId, ct);
                        if (existing != null)
                        {
                            CommandReceipt existingReceipt = existing.FindReceipt(command.CommandId);
                            if (existingReceipt != null)
                            {
                                if (string.Equals(existingReceipt.RequestHash, requestHash, StringComparison.Ordinal))
                                {
                                    _activeEnvelope = existing;
                                    return CommandResult.Ok(command.CommandId, existing.State, existingReceipt.EffectSummaries, true);
                                }
                                return CommandResult.Fail(
                                    command.CommandId,
                                    ErrorCodes.DuplicateCommandMismatch,
                                    "CommandId CreateLife bị trùng với payload khác.",
                                    false,
                                    existing.State != null ? existing.State.Revision : 0);
                            }
                        }
                    }
                }

                // 2. Apply pure domain simulation on copy-on-write candidate
                GameState baseState = currentEnv != null ? currentEnv.State : null;
                DomainResult domainRes = _simulation.Apply(baseState, command, _catalog);
                if (!domainRes.Success)
                {
                    return CommandResult.Fail(
                        command.CommandId,
                        domainRes.Error.Code,
                        domainRes.Error.Message,
                        domainRes.Error.Retryable,
                        domainRes.Error.CurrentRevision);
                }

                string nowUtc = DateTime.UtcNow.ToString("o");
                if (string.IsNullOrEmpty(domainRes.NextState.CreatedAtUtc))
                {
                    domainRes.NextState.CreatedAtUtc = nowUtc;
                }
                domainRes.NextState.UpdatedAtUtc = nowUtc;

                // 3. Build next envelope with receipt
                SaveEnvelope nextEnv = new SaveEnvelope();
                nextEnv.State = domainRes.NextState;
                if (currentEnv != null && !isBranch)
                {
                    for (int i = 0; i < currentEnv.Receipts.Count; i++)
                    {
                        nextEnv.Receipts.Add(currentEnv.Receipts[i].Clone());
                    }
                }
                nextEnv.Receipts.Add(new CommandReceipt
                {
                    CommandId = command.CommandId,
                    RequestHash = requestHash,
                    RevisionAfter = domainRes.NextState.Revision,
                    EffectSummaries = new List<string>(domainRes.EffectSummaries)
                });
                // Bound stored receipts to last 200 commands to keep save compact
                if (nextEnv.Receipts.Count > 200)
                {
                    nextEnv.Receipts.RemoveRange(0, nextEnv.Receipts.Count - 200);
                }

                // 4. Atomic commit (do not pass cancellation token after irreversible commit starts)
                long expectedRev = (isCreate || isBranch) ? 0L : currentEnv.State.Revision;
                try
                {
                    await _saveStore.CommitAsync(nextEnv, expectedRev, CancellationToken.None);
                }
                catch (Exception ex)
                {
                    return CommandResult.Fail(
                        command.CommandId,
                        ErrorCodes.PersistenceError,
                        "Lỗi lưu dữ liệu: " + ex.Message,
                        true,
                        baseState != null ? baseState.Revision : 0);
                }

                // 5. Publish active state only after commit succeeded
                if (!isBranch)
                {
                    _activeEnvelope = nextEnv;
                }
                return CommandResult.Ok(command.CommandId, nextEnv.State, domainRes.EffectSummaries, false);
            }
            finally
            {
                _commandLock.Release();
            }
        }

        public async Task SavePresentationAsync(PresentationState presentation, CancellationToken ct)
        {
            if (presentation == null) return;
            await _commandLock.WaitAsync(ct);
            try
            {
                if (_activeEnvelope == null || _activeEnvelope.State == null) return;
                _activeEnvelope.State.Presentation = presentation.Clone();
                await _saveStore.SavePresentationOnlyAsync(_activeEnvelope.State.SaveId, _activeEnvelope.State.Presentation, ct);
            }
            finally
            {
                _commandLock.Release();
            }
        }
    }
}
