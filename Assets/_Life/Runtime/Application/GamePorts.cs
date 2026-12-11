using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Life.Domain.Commands;
using Life.Domain.Events;
using Life.Domain.Model;

namespace Life.Application
{
    public interface IGameGateway
    {
        string ActiveSaveId { get; }
        GameCatalog Catalog { get; }
        Task<List<SaveSlotSummary>> ListSavesAsync(CancellationToken ct);
        Task<GameSnapshot> LoadSaveAsync(string saveId, CancellationToken ct);
        Task<GameSnapshot> GetSnapshotAsync(CancellationToken ct);
        Task<CommandResult> ExecuteAsync(GameCommand command, CancellationToken ct);
        Task SavePresentationAsync(PresentationState presentation, CancellationToken ct);
    }

    public interface ISaveStore
    {
        Task<List<SaveSlotSummary>> ListSlotsAsync(CancellationToken ct);
        Task<SaveEnvelope> LoadAsync(string saveId, CancellationToken ct);
        Task CommitAsync(SaveEnvelope next, long expectedRevision, CancellationToken ct);
        Task SavePresentationOnlyAsync(string saveId, PresentationState presentation, CancellationToken ct);
        Task<bool> DeleteSlotAsync(string saveId, CancellationToken ct);
    }

    public interface ICatalogRepository
    {
        GameCatalog LoadCatalog();
    }
}
