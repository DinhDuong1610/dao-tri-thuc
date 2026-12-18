using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DaoTriThuc.Application.Ports;

namespace DaoTriThuc.Infrastructure.Mock
{
    public abstract class MockBackendBase
    {
        protected readonly object _gate = new object();
        private readonly Dictionary<string, (object Request, object Response)> _commands =
            new Dictionary<string, (object Request, object Response)>();
        private BackendException? _nextError;

        public int SimulatedLatencyMs { get; set; }

        public void FailNextCall(string code) => FailNextWithDetails(code, null);

        public void FailNextWithDetails(string code, string? details)
        {
            lock (_gate)
            {
                _nextError = Error(code ?? throw new ArgumentNullException(nameof(code)), details);
            }
        }

        public Task<LogClientErrorResponse> LogClientErrorAsync(LogClientErrorRequest request, CancellationToken ct) =>
            Call(() => new LogClientErrorResponse(), ct);

        public Task<LogPilotEventResponse> LogPilotEventAsync(LogPilotEventRequest request, CancellationToken ct) =>
            Call(() => new LogPilotEventResponse(), ct);

        protected virtual void BeforeCall() { }

        protected async Task<T> Call<T>(Func<T> action, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            int latency = SimulatedLatencyMs;
            if (latency > 0)
            {
                await Task.Delay(latency, ct).ConfigureAwait(false);
            }

            lock (_gate)
            {
                ct.ThrowIfCancellationRequested();
                if (_nextError != null)
                {
                    var error = _nextError;
                    _nextError = null;
                    throw error;
                }

                BeforeCall();
                return action();
            }
        }

        protected T Write<T>(string key, object request, Func<T> action, Func<object, bool>? matches = null)
        {
            if (string.IsNullOrWhiteSpace(key)) throw Error(BackendErrorCodes.ValidationFailed);
            if (_commands.TryGetValue(key, out var previous))
            {
                if (!(matches?.Invoke(previous.Request) ?? Equals(request, previous.Request)) ||
                    previous.Response is not T response)
                {
                    throw Error(BackendErrorCodes.IdempotencyMismatch);
                }

                return response;
            }

            T result = action();
            _commands.Add(key, (request, result!));
            return result;
        }

        protected static string Id(int value) => $"00000000-0000-4000-8000-{value:D12}";

        protected static BackendException Error(string code, string? details = null)
        {
            int httpStatus = code switch
            {
                BackendErrorCodes.Unauthenticated or BackendErrorCodes.InvalidCredentials => 401,
                BackendErrorCodes.Forbidden => 403,
                BackendErrorCodes.NotFound => 404,
                BackendErrorCodes.IdempotencyMismatch or BackendErrorCodes.VersionConflict
                    or BackendErrorCodes.ConfigMismatch => 409,
                BackendErrorCodes.AccountLocked => 423,
                BackendErrorCodes.ClientOutdated => 426,
                BackendErrorCodes.RateLimited => 429,
                BackendErrorCodes.Internal => 500,
                _ => 400
            };
            return new BackendException(code, httpStatus, details);
        }

        protected static bool IslandRequestsMatch(IslandCommandRequest saved, IslandCommandRequest current)
        {
            var oldCommand = saved.Command;
            var command = current.Command;
            return saved.ExpectedVersion == current.ExpectedVersion && saved.IdempotencyKey == current.IdempotencyKey &&
                (oldCommand with { Cell = command.Cell, Placements = command.Placements }) == command &&
                SameCell(oldCommand.Cell, command.Cell) && SamePlacements();

            bool SamePlacements()
            {
                if (oldCommand.Placements == null || command.Placements == null)
                {
                    return oldCommand.Placements == command.Placements;
                }

                return oldCommand.Placements.Count == command.Placements.Count &&
                    oldCommand.Placements.Zip(command.Placements, (left, right) =>
                        left.BuildingId == right.BuildingId && left.Rotation == right.Rotation &&
                        SameCell(left.Cell, right.Cell)).All(equal => equal);
            }
        }

        protected static bool SameCell(IReadOnlyList<int>? left,
            IReadOnlyList<int>? right) =>
            left == null || right == null ? left == right : left.SequenceEqual(right);

        protected T WriteReport<T>(ReportWaveRequest request, Func<ReportWaveRequest, T> action)
        {
            if (request.EnemyKillsByType == null || request.RobotsAliveBySquad == null || request.LowestStructureHp == null)
                throw Error(BackendErrorCodes.ImplausibleResult, "{\"rule\":\"missingMap\"}");
            var snapshot = request with
            {
                EnemyKillsByType = request.EnemyKillsByType.ToDictionary(x => x.Key, x => x.Value),
                RobotsAliveBySquad = request.RobotsAliveBySquad.ToDictionary(x => x.Key, x => x.Value),
                LowestStructureHp = request.LowestStructureHp.ToDictionary(x => x.Key, x => x.Value)
            };
            return Write(request.IdempotencyKey, snapshot, () => action(snapshot), previous => previous is ReportWaveRequest old &&
                (old with
                {
                    EnemyKillsByType = snapshot.EnemyKillsByType,
                    RobotsAliveBySquad = snapshot.RobotsAliveBySquad,
                    LowestStructureHp = snapshot.LowestStructureHp
                }) == snapshot &&
                Same(old.EnemyKillsByType, snapshot.EnemyKillsByType) &&
                Same(old.RobotsAliveBySquad, snapshot.RobotsAliveBySquad) &&
                Same(old.LowestStructureHp, snapshot.LowestStructureHp));
        }

        protected static bool Same<TKey>(IReadOnlyDictionary<TKey, int> left, IReadOnlyDictionary<TKey, int> right) =>
            left.Count == right.Count && left.All(pair => right.TryGetValue(pair.Key, out int n) && n == pair.Value);
    }
}
