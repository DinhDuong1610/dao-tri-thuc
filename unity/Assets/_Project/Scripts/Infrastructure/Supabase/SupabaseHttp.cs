#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using DaoTriThuc.Application.Ports;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json.Serialization;

namespace DaoTriThuc.Infrastructure.Supabase
{
    public sealed partial class SupabaseBackendClient
    {
        private static readonly JsonSerializerSettings _json = new()
        {
            ContractResolver = new DefaultContractResolver { NamingStrategy = new CamelCaseNamingStrategy() },
            NullValueHandling = NullValueHandling.Ignore,
            DateParseHandling = DateParseHandling.None
        };

        private async Task<T> CallAsync<T>(string path, object request, CancellationToken ct,
            bool anonymous = false, string? key = null) where T : class
        {
            ct.ThrowIfCancellationRequested();
            if (key != null && (!Guid.TryParseExact(key, "D", out _) || key.Length != 36 ||
                key[14] != '4' || !"89abAB".Contains(key[19])))
                throw new BackendException(BackendErrorCodes.ValidationFailed, 400, null);
            string body = JsonConvert.SerializeObject(request, _json);
            int generation = Volatile.Read(ref _loginGeneration);
            var session = anonymous ? null : _sessions.Load() ?? throw Unauthorized();
            if (session != null && ValidateSession(session) <= DateTimeOffset.UtcNow)
                session = await RefreshAsync(session, generation, ct);

            JObject result;
            try
            {
                result = await SendAsync(path, body, session, key, ct);
            }
            catch (BackendException ex) when (session != null && ex.Code == BackendErrorCodes.Unauthenticated)
            {
                session = await RefreshAsync(session, generation, ct);
                try
                {
                    result = await SendAsync(path, body, session, key, ct);
                }
                catch (BackendException second) when (second.Code == BackendErrorCodes.Unauthenticated)
                {
                    if (_sessions.Load() == session)
                        _sessions.Clear();
                    throw;
                }
            }

            if (!result.HasValues && typeof(T) != typeof(LogClientErrorResponse) && typeof(T) != typeof(LogPilotEventResponse))
                throw InvalidResponse();
            try
            {
                return result.ToObject<T>(JsonSerializer.Create(_json)) ?? throw InvalidResponse();
            }
            catch (JsonException)
            {
                throw InvalidResponse();
            }
        }

        private async Task<JObject> SendAsync(string path, string body, SessionTokens? session,
            string? key, CancellationToken ct)
        {
            var headers = new Dictionary<string, string>
            {
                ["apikey"] = _anonKey,
                ["x-dtt-client"] = "game/" + _clientVersion
            };
            if (session != null)
                headers["Authorization"] = "Bearer " + session.AccessToken;
            if (key != null)
                headers["Idempotency-Key"] = key;

            for (int retry = 0; ; retry++)
            {
                ct.ThrowIfCancellationRequested();
                using var deadline = CancellationTokenSource.CreateLinkedTokenSource(ct);
                deadline.CancelAfter(_timeout);
                try
                {
                    var (status, json) = await _transport.PostAsync(_url + path, headers, body, deadline.Token);
                    deadline.Token.ThrowIfCancellationRequested();
                    if (status < 500 || retry == 3)
                        return Decode(status, json);
                }
                catch (Exception ex) when (ex is OperationCanceledException or TimeoutException && !ct.IsCancellationRequested)
                {
                    if (retry == 3)
                        throw new BackendException("TIMEOUT", 0, null);
                }
                catch (IOException)
                {
                    ct.ThrowIfCancellationRequested();
                    if (retry == 3)
                        throw new BackendException("NETWORK", 0, null);
                }
                await _delay(TimeSpan.FromSeconds(1 << retry), ct);
            }
        }

        private static BackendException InvalidResponse() => new(BackendErrorCodes.Internal, 502, null);

        private static JObject Decode(int status, string json)
        {
            JObject? data = null;
            try
            {
                data = JsonConvert.DeserializeObject<JObject>(json, _json);
            }
            catch (JsonException)
            {
                // Proxies can return plain text or HTML. Preserve the HTTP status.
            }
            var error = data?["error"] as JObject;
            if (status == 200 && error == null)
                return data ?? throw InvalidResponse();

            bool rpc = data?["code"]?.ToString() == "P0001";
            string? code = rpc ? data?["message"]?.ToString() : error?["code"]?.ToString();
            var details = rpc ? data?["details"] : error?["details"];
            if (code == null || !Regex.IsMatch(code, @"\A[A-Z][A-Z0-9_]{0,79}\z"))
            {
                code = status switch
                {
                    400 => BackendErrorCodes.ValidationFailed,
                    401 => BackendErrorCodes.Unauthenticated,
                    403 => BackendErrorCodes.Forbidden,
                    404 => BackendErrorCodes.NotFound,
                    409 => BackendErrorCodes.VersionConflict,
                    423 => BackendErrorCodes.AccountLocked,
                    426 => BackendErrorCodes.ClientOutdated,
                    429 => BackendErrorCodes.RateLimited,
                    _ => BackendErrorCodes.Internal
                };
            }
            throw new BackendException(code, status, details?.Type == JTokenType.String
                ? details.Value<string>() : details?.ToString(Formatting.None));
        }
    }
}
