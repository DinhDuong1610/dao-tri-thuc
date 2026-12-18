#nullable enable
using System;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using DaoTriThuc.Application.Ports;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace DaoTriThuc.Infrastructure.Supabase
{
    public sealed partial class SupabaseBackendClient
    {
        private readonly SemaphoreSlim _refreshGate = new(1, 1);
        private int _loginGeneration;

        private static BackendException Unauthorized() => new(BackendErrorCodes.Unauthenticated, 401, null);

        private static DateTimeOffset ValidateSession(SessionTokens session)
        {
            if (session == null || string.IsNullOrWhiteSpace(session.AccessToken) ||
                string.IsNullOrWhiteSpace(session.RefreshToken) ||
                !DateTimeOffset.TryParse(session.ExpiresAt, CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeUniversal, out var expires))
                throw InvalidResponse();
            return expires;
        }

        private async Task<SessionTokens> RefreshAsync(SessionTokens previous, int generation, CancellationToken ct)
        {
            await _refreshGate.WaitAsync(ct);
            try
            {
                var current = _sessions.Load() ?? throw Unauthorized();
                // Only join a refresh of this session. Never replay a command under a new login.
                if (generation != Volatile.Read(ref _loginGeneration))
                    throw Unauthorized();
                if (current != previous)
                    return current;

                string json = JsonConvert.SerializeObject(new { refresh_token = current.RefreshToken });
                JObject response;
                try
                {
                    response = await SendAsync("/auth/v1/token?grant_type=refresh_token", json, null, null, ct);
                }
                catch (BackendException ex) when (ex.HttpStatus is 400 or 401 or 403 or 422)
                {
                    if (_sessions.Load() == current)
                        _sessions.Clear();
                    throw Unauthorized();
                }

                if (response["access_token"]?.Type != JTokenType.String ||
                    response["refresh_token"]?.Type != JTokenType.String)
                    throw InvalidResponse();
                var session = new SessionTokens(response.Value<string>("access_token") ?? "",
                    response.Value<string>("refresh_token") ?? "", Expiration(response).ToString("O"));
                ValidateSession(session);
                if (_sessions.Load() != current)
                    throw Unauthorized();
                _sessions.Save(session);
                return session;
            }
            finally
            {
                _refreshGate.Release();
            }
        }

        private static DateTimeOffset Expiration(JObject response)
        {
            if (long.TryParse(response["expires_at"]?.ToString(), out long seconds) &&
                seconds > 0 && seconds <= DateTimeOffset.MaxValue.ToUnixTimeSeconds())
                return DateTimeOffset.FromUnixTimeSeconds(seconds);
            if (int.TryParse(response["expires_in"]?.ToString(), out int duration) && duration > 0)
                return DateTimeOffset.UtcNow.AddSeconds(duration);
            throw InvalidResponse();
        }
    }
}
