using System.Collections.Generic;

namespace DaoTriThuc.Application.Ports
{
    public record BuildingPlacement(string BuildingId, IReadOnlyList<int> Cell, int Rotation);
    public record IslandCommand(string Kind, string? Type = null, IReadOnlyList<int>? Cell = null, int? Rotation = null,
        string? BuildingId = null, IReadOnlyList<BuildingPlacement>? Placements = null, string? Name = null);
    public record IslandCommandRequest(string IdempotencyKey, int ExpectedVersion, IslandCommand Command);
    public record IslandLedgerEntry(int Delta, string Kind);
    public record IslandCommandResponse(GetIslandResponse Island, int Balance, IslandLedgerEntry? LedgerEntry);

    public record LogClientErrorRequest(string ClientVersion, string Scene, string Message, string Stack,
        string? IdempotencyKey)
    {
        // Preserve absent keys when reading legacy JSON. New calls generate once before HTTP retries.
        public LogClientErrorRequest() : this("", "", "", "", null) { }

        public LogClientErrorRequest(string clientVersion, string scene, string message, string stack)
            : this(clientVersion, scene, message, stack, System.Guid.NewGuid().ToString()) { }
    }

    public record LogPilotEventRequest(string Kind, IReadOnlyDictionary<string, object?> Payload,
        string? IdempotencyKey = null);
    public record LogClientErrorResponse();
    public record LogPilotEventResponse();
}
