#nullable enable
using System;
using System.Threading;
using System.Threading.Tasks;
using DaoTriThuc.Application.Ports;

namespace DaoTriThuc.Infrastructure.Supabase
{
    public sealed partial class SupabaseBackendClient : IBackendClient
    {
        private const string _edge = "/functions/v1/";
        private const string _rpc = "/rest/v1/rpc/";
        private readonly string _url;
        private readonly string _anonKey;
        private readonly string _clientVersion;
        private readonly string? _configVersion;
        private readonly IHttpTransport _transport;
        private readonly ISessionStore _sessions;
        private readonly TimeSpan _timeout;
        private readonly Func<TimeSpan, CancellationToken, Task> _delay;

        public SupabaseBackendClient(string url, string anonKey, string clientVersion, IHttpTransport transport,
            ISessionStore sessions, string? configVersion = null, TimeSpan? timeout = null,
            Func<TimeSpan, CancellationToken, Task>? delay = null)
        {
            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) ||
                (uri.Scheme != "https" && !(uri.Scheme == "http" && uri.IsLoopback)) ||
                uri.UserInfo != "" || uri.Query != "" || uri.Fragment != "")
                throw new ArgumentException("Invalid Supabase URL.", nameof(url));
            if (string.IsNullOrWhiteSpace(anonKey) || anonKey.Contains("\r") || anonKey.Contains("\n"))
                throw new ArgumentException("Invalid public key.", nameof(anonKey));
            if (!Version.TryParse(clientVersion, out _))
                throw new ArgumentException("Invalid client version.", nameof(clientVersion));
            _url = url.TrimEnd('/');
            _anonKey = anonKey;
            _clientVersion = clientVersion;
            _configVersion = configVersion;
            _transport = transport;
            _sessions = sessions;
            _timeout = timeout ?? TimeSpan.FromSeconds(12);
            _delay = delay ?? Task.Delay;
        }

        public async Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken ct)
        {
            var response = await CallAsync<LoginResponse>(_edge + "auth-login",
                request with { ClientVersion = _clientVersion }, ct, anonymous: true);
            CheckVersion(response.MinClientVersion);
            ValidateSession(response.Session);
            if (response.Student == null || string.IsNullOrEmpty(response.Student.Id))
                throw InvalidResponse();
            Interlocked.Increment(ref _loginGeneration);
            _sessions.Save(response.Session);
            return response;
        }

        public async Task<GetAppConfigResponse> GetAppConfigAsync(GetAppConfigRequest request, CancellationToken ct)
        {
            var response = await CallAsync<GetAppConfigResponse>(_rpc + "get_app_config", request, ct, anonymous: true);
            CheckVersion(response.MinClientVersion);
            return response;
        }

        private void CheckVersion(string minimum)
        {
            if (!Version.TryParse(minimum, out var required))
                throw InvalidResponse();
            if (new Version(_clientVersion) < required)
                throw new BackendException(BackendErrorCodes.ClientOutdated, 426, null);
        }

        public Task<GetRegionSnapshotResponse> GetRegionSnapshotAsync(GetRegionSnapshotRequest request, CancellationToken ct) =>
            CallAsync<GetRegionSnapshotResponse>(_rpc + "get_region_snapshot",
                new { p_since_event_id = request.SinceEventId }, ct);

        public Task<GetIslandResponse> GetIslandAsync(GetIslandRequest request, CancellationToken ct) =>
            CallAsync<GetIslandResponse>(_rpc + "get_island",
                new { p_student_id = request.StudentId }, ct);

        public Task<GetMissionsResponse> GetMissionsAsync(GetMissionsRequest request, CancellationToken ct) =>
            CallAsync<GetMissionsResponse>(_rpc + "get_missions",
                request, ct);

        public Task<GetWalletResponse> GetWalletAsync(GetWalletRequest request, CancellationToken ct) =>
            CallAsync<GetWalletResponse>(_rpc + "get_wallet",
                new { p_limit = request.Limit }, ct);

        public Task<GetContestBoardResponse> GetContestBoardAsync(GetContestBoardRequest request, CancellationToken ct) =>
            CallAsync<GetContestBoardResponse>(_rpc + "get_contest_board",
                new { p_contest_id = request.ContestId }, ct);

        public async Task<StartAttemptResponse> StartAttemptAsync(StartAttemptRequest request, CancellationToken ct)
        {
            var response = await CallAsync<StartAttemptResponse>(_edge + "attempt-start",
                request, ct, key: request.IdempotencyKey);
            if (_configVersion != null && response.ConfigVersion != _configVersion)
                throw new BackendException(BackendErrorCodes.ConfigMismatch, 409, null);
            return response;
        }

        public Task<AttemptState> GetAttemptStateAsync(GetAttemptStateRequest request, CancellationToken ct) =>
            CallAsync<AttemptState>(_edge + "get-attempt-state",
                request, ct);

        public Task<SubmitAnswerResponse> SubmitAnswerAsync(SubmitAnswerRequest request, CancellationToken ct) =>
            CallAsync<SubmitAnswerResponse>(_edge + "answer-submit",
                request, ct, key: request.IdempotencyKey);

        public Task<StartWaveResponse> StartWaveAsync(StartWaveRequest request, CancellationToken ct) =>
            CallAsync<StartWaveResponse>(_edge + "wave-start",
                request, ct, key: request.IdempotencyKey);

        public Task<ReportWaveResponse> ReportWaveAsync(ReportWaveRequest request, CancellationToken ct) =>
            CallAsync<ReportWaveResponse>(_edge + "wave-checkpoint",
                request, ct, key: request.IdempotencyKey);

        public Task<FinishAttemptResponse> FinishAttemptAsync(FinishAttemptRequest request, CancellationToken ct) =>
            CallAsync<FinishAttemptResponse>(_edge + "attempt-finish",
                request, ct, key: request.IdempotencyKey);

        public Task<IslandCommandResponse> IslandCommandAsync(IslandCommandRequest request, CancellationToken ct) =>
            CallAsync<IslandCommandResponse>(_rpc + "island_command",
                new { p = request }, ct, key: request.IdempotencyKey);

        public Task<LogClientErrorResponse> LogClientErrorAsync(LogClientErrorRequest request, CancellationToken ct) =>
            CallAsync<LogClientErrorResponse>(_rpc + "log_client_error",
                request, ct, anonymous: _sessions.Load() == null);

        public Task<LogPilotEventResponse> LogPilotEventAsync(LogPilotEventRequest request, CancellationToken ct) =>
            CallAsync<LogPilotEventResponse>(_rpc + "log_pilot_event",
                request, ct);
    }
}
