using System.Threading;
using System.Threading.Tasks;

namespace DaoTriThuc.Application.Ports
{
    public interface IBackendClient
    {
        Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken ct);

        Task<GetAppConfigResponse> GetAppConfigAsync(GetAppConfigRequest request, CancellationToken ct);

        Task<GetRegionSnapshotResponse> GetRegionSnapshotAsync(GetRegionSnapshotRequest request, CancellationToken ct);

        Task<GetIslandResponse> GetIslandAsync(GetIslandRequest request, CancellationToken ct);

        Task<GetMissionsResponse> GetMissionsAsync(GetMissionsRequest request, CancellationToken ct);

        Task<GetWalletResponse> GetWalletAsync(GetWalletRequest request, CancellationToken ct);

        Task<GetContestBoardResponse> GetContestBoardAsync(GetContestBoardRequest request, CancellationToken ct);

        Task<StartAttemptResponse> StartAttemptAsync(StartAttemptRequest request, CancellationToken ct);

        Task<AttemptState> GetAttemptStateAsync(GetAttemptStateRequest request, CancellationToken ct);

        Task<SubmitAnswerResponse> SubmitAnswerAsync(SubmitAnswerRequest request, CancellationToken ct);

        Task<StartWaveResponse> StartWaveAsync(StartWaveRequest request, CancellationToken ct);

        Task<ReportWaveResponse> ReportWaveAsync(ReportWaveRequest request, CancellationToken ct);

        Task<FinishAttemptResponse> FinishAttemptAsync(FinishAttemptRequest request, CancellationToken ct);

        Task<IslandCommandResponse> IslandCommandAsync(IslandCommandRequest request, CancellationToken ct);

        Task<LogClientErrorResponse> LogClientErrorAsync(LogClientErrorRequest request, CancellationToken ct);

        Task<LogPilotEventResponse> LogPilotEventAsync(LogPilotEventRequest request, CancellationToken ct);
    }
}
