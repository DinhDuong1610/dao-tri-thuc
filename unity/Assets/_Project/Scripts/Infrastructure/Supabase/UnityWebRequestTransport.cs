#if UNITY_5_3_OR_NEWER
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine.Networking;

namespace DaoTriThuc.Infrastructure.Supabase
{
    public sealed class UnityWebRequestTransport : IHttpTransport
    {
        public async Task<(int Status, string Body)> PostAsync(string url, IReadOnlyDictionary<string, string> headers,
            string json, CancellationToken ct)
        {
            using var request = new UnityWebRequest(url, "POST")
            {
                uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json)),
                downloadHandler = new DownloadHandlerBuffer(),
                redirectLimit = 0
            };
            request.SetRequestHeader("Content-Type", "application/json");
            foreach (var pair in headers)
                request.SetRequestHeader(pair.Key, pair.Value);
            ct.ThrowIfCancellationRequested();
            var operation = request.SendWebRequest();
            // Abort only on the Unity thread, even when CancelAfter fires on a timer thread.
            while (!operation.isDone)
            {
                if (ct.IsCancellationRequested)
                {
                    request.Abort();
                    ct.ThrowIfCancellationRequested();
                }
                await Task.Yield();
            }
            ct.ThrowIfCancellationRequested();
            if (request.result is UnityWebRequest.Result.ConnectionError or UnityWebRequest.Result.DataProcessingError)
                throw new IOException("HTTP connection failed.");
            return ((int)request.responseCode, request.downloadHandler.text);
        }
    }
}
#endif
