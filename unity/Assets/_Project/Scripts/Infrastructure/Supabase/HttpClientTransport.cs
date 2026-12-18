#if !UNITY_5_3_OR_NEWER
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace DaoTriThuc.Infrastructure.Supabase
{
    public sealed class HttpClientTransport : IHttpTransport
    {
        private readonly HttpClient _client;

        public HttpClientTransport(HttpClient client) => _client = client;

        public async Task<(int Status, string Body)> PostAsync(string url, IReadOnlyDictionary<string, string> headers,
            string json, CancellationToken ct)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, url);
            request.Content = new StringContent(json, Encoding.UTF8, "application/json");
            foreach (var pair in headers)
                request.Headers.Add(pair.Key, pair.Value);
            try
            {
                using var response = await _client.SendAsync(request, ct);
                return ((int)response.StatusCode, await response.Content.ReadAsStringAsync());
            }
            catch (HttpRequestException)
            {
                throw new IOException("HTTP connection failed.");
            }
        }
    }
}
#endif
