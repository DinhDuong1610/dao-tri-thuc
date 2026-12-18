using System;
using System.Threading;
using System.Threading.Tasks;

namespace DaoTriThuc.Application.Ports
{
    public interface ITelemetry
    {
        void StartSession();
        void EndSession();
        void MissionComplete(Guid assignmentId);
        void PracticeReturn(Guid assignmentId);
        void ClientError(string clientVersion, string scene, string errorCode);
        Task FlushAsync(CancellationToken ct);
    }
}
