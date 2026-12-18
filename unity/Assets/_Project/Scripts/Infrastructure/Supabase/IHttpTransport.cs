#nullable enable
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace DaoTriThuc.Infrastructure.Supabase
{
    public interface IHttpTransport
    {
        // Return HTTP failures as responses. Signal connection failures with IOException.
        Task<(int Status, string Body)> PostAsync(string url, IReadOnlyDictionary<string, string> headers,
            string json, CancellationToken ct);
    }
}
