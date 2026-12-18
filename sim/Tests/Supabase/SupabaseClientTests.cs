using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using DaoTriThuc.Application.Ports;
using DaoTriThuc.Domain.Common;
using DaoTriThuc.Infrastructure.Supabase;
using DaoTriThuc.Infrastructure.Telemetry;
using DaoTriThuc.Tests.Ports;
using NUnit.Framework;

namespace DaoTriThuc.Tests.Supabase
{
    public sealed class SupabaseClientTests
    {
        private sealed class Server : HttpMessageHandler
        {
            public readonly List<(string Path, string? Auth, string? Key, string Body)> Requests = new();
            public readonly Queue<(int Status, string Body)> Responses = new();

            protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
                Assert.That(request.RequestUri!.Host, Is.EqualTo("example.invalid"));
                Assert.That(request.Headers.GetValues("apikey").Single(), Is.EqualTo("public-test"));
                Assert.That(request.Headers.GetValues("x-dtt-client").Single(), Is.EqualTo("game/0.1.0"));
                Assert.That(request.Content!.Headers.ContentType!.MediaType, Is.EqualTo("application/json"));
                request.Headers.TryGetValues("Idempotency-Key", out var keys);
                Requests.Add((request.RequestUri.PathAndQuery, request.Headers.Authorization?.ToString(),
                    keys?.Single(), await request.Content.ReadAsStringAsync(ct)));
                var (status, body) = Responses.Dequeue();
                if (status == 0)
                    throw new HttpRequestException();
                if (status == -1)
                    await Task.Delay(Timeout.Infinite, ct);
                return new HttpResponseMessage((HttpStatusCode)status) { Content = new StringContent(body) };
            }
        }

        private readonly JsonSerializerOptions _options = new(JsonSerializerDefaults.Web);
        private Server _server = null!;
        private HttpClient _http = null!;
        private InMemorySessionStore _store = null!;
        private IBackendClient _client = null!;
        private readonly List<double> _seconds = new();

        [SetUp]
        public void Setup()
        {
            _server = new Server();
            _http = new HttpClient(_server);
            _store = new InMemorySessionStore();
            _store.Save(new("old", "refresh", "2099-01-01T00:00:00Z"));
            _seconds.Clear();
            _client = Create();
        }

        private IBackendClient Create(int timeoutMs = 5000) =>
            new SupabaseBackendClient("https://example.invalid/", "public-test", "0.1.0",
                new HttpClientTransport(_http), _store, "1.1.0", TimeSpan.FromMilliseconds(timeoutMs),
                (duration, _) => { _seconds.Add(duration.TotalSeconds); return Task.CompletedTask; });

        [TearDown]
        public void DisposeClient() => _http.Dispose();

        private static string Example(string file) =>
            File.ReadAllText(Path.Combine(TestPaths.RepositoryRoot(), "content", "examples", "api", file + ".json"));

        [TestCase("auth-login", nameof(IBackendClient.LoginAsync))]
        [TestCase("get_app_config", nameof(IBackendClient.GetAppConfigAsync))]
        [TestCase("get_region_snapshot", nameof(IBackendClient.GetRegionSnapshotAsync))]
        [TestCase("get_island", nameof(IBackendClient.GetIslandAsync))]
        [TestCase("get_missions", nameof(IBackendClient.GetMissionsAsync))]
        [TestCase("get_wallet", nameof(IBackendClient.GetWalletAsync))]
        [TestCase("get_contest_board", nameof(IBackendClient.GetContestBoardAsync))]
        [TestCase("attempt-start", nameof(IBackendClient.StartAttemptAsync))]
        [TestCase("get-attempt-state", nameof(IBackendClient.GetAttemptStateAsync))]
        [TestCase("answer-submit", nameof(IBackendClient.SubmitAnswerAsync))]
        [TestCase("wave-start", nameof(IBackendClient.StartWaveAsync))]
        [TestCase("wave-checkpoint", nameof(IBackendClient.ReportWaveAsync))]
        [TestCase("attempt-finish", nameof(IBackendClient.FinishAttemptAsync))]
        [TestCase("island_command", nameof(IBackendClient.IslandCommandAsync))]
        [TestCase("log_client_error", nameof(IBackendClient.LogClientErrorAsync))]
        [TestCase("log_pilot_event", nameof(IBackendClient.LogPilotEventAsync))]
        public async Task ContractPair(string endpoint, string methodName)
        {
            var method = typeof(IBackendClient).GetMethod(methodName)!;
            string request = Example(endpoint + ".request");
            string response = Example(endpoint + ".response");
            _server.Responses.Enqueue((200, response));
            var dto = Newtonsoft.Json.JsonConvert.DeserializeObject(request, method.GetParameters()[0].ParameterType);
            var task = (Task)method.Invoke(_client, new[] { dto, CancellationToken.None })!;
            await task;
            object result = method.ReturnType.GetProperty("Result")!.GetValue(task)!;
            var expected = JsonSerializer.Deserialize(response, result.GetType(), _options);
            Assert.That(JsonNode.DeepEquals(JsonSerializer.SerializeToNode(result, _options),
                JsonSerializer.SerializeToNode(expected, _options)), Is.True);
            var sent = _server.Requests.Single();
            string prefix = endpoint.Contains('-') ? "/functions/v1/" : "/rest/v1/rpc/";
            Assert.That(sent.Path, Is.EqualTo(prefix + endpoint));
            Assert.That(sent.Auth, Is.EqualTo(endpoint is "auth-login" or "get_app_config" ? null : "Bearer old"));
            var input = JsonNode.Parse(request)!;
            // log_* RPCs carry idempotencyKey in the body, not the header.
            Assert.That(sent.Key, Is.EqualTo(endpoint.StartsWith("log_") ? null : (string?)input["idempotencyKey"]));
            var wire = endpoint switch
            {
                "get_region_snapshot" => new JsonObject { ["p_since_event_id"] = input["sinceEventId"]!.DeepClone() },
                "get_island" => new JsonObject { ["p_student_id"] = input["studentId"]!.DeepClone() },
                "get_wallet" => new JsonObject { ["p_limit"] = input["limit"]!.DeepClone() },
                "get_contest_board" => new JsonObject { ["p_contest_id"] = input["contestId"]!.DeepClone() },
                "island_command" => new JsonObject { ["p"] = input },
                _ => input
            };
            Assert.That(JsonNode.DeepEquals(JsonNode.Parse(sent.Body), wire), Is.True, endpoint);
            if (result is LoginResponse login)
                Assert.That(_store.Load(), Is.EqualTo(login.Session));
        }

        private sealed class Clock : IClock
        {
            public long UtcNowUnixMs { get; set; }
        }

        [Test]
        public async Task AnonymousClientErrorKeepsKeyWhenResponseIsLost()
        {
            _store.Clear();
            _server.Responses.Enqueue((0, ""));
            _server.Responses.Enqueue((200, "{}"));
            await _client.LogClientErrorAsync(new("0.1", "Login", "TIMEOUT", ""), default);
            Assert.That(_server.Requests.Count, Is.EqualTo(2));
            Assert.That(_server.Requests[0].Auth, Is.Null);
            Assert.That(_server.Requests[1].Body, Is.EqualTo(_server.Requests[0].Body));
            Assert.That(Guid.TryParse((string?)JsonNode.Parse(_server.Requests[0].Body)!["idempotencyKey"],
                out _), Is.True);
        }

        [Test]
        public async Task TelemetrySurvivesOfflineRestartAndOnlyDrainsForItsOwner()
        {
            string directory = Directory.CreateTempSubdirectory().FullName;
            try
            {
                var owner = Guid.NewGuid();
                var current = owner;
                var clock = new Clock();
                PilotTelemetry Open() => new(directory, owner, () => current, _client, clock);
                var queue = Open();
                queue.StartSession();
                queue.StartSession();
                var assignment = Guid.NewGuid();
                queue.MissionComplete(assignment);
                queue.PracticeReturn(assignment);
                queue.ClientError("0.1", "Region", "NETWORK");
                clock.UtcNowUnixMs = 43500;
                queue.EndSession();
                queue.EndSession();
                for (int i = 0; i < 4; i++)
                    _server.Responses.Enqueue((0, ""));
                await queue.FlushAsync(default);
                Assert.That(_server.Requests.Count, Is.EqualTo(4));
                queue = Open();
                current = Guid.NewGuid();
                await queue.FlushAsync(default);
                Assert.That(_server.Requests.Count, Is.EqualTo(4));
                current = owner;
                _server.Responses.Enqueue((400, "{\"code\":\"P0001\",\"message\":\"RATE_LIMITED\"}"));
                await queue.FlushAsync(default);
                for (int i = 0; i < 5; i++)
                    _server.Responses.Enqueue((200, "{}"));
                await Task.WhenAll(queue.FlushAsync(default), queue.FlushAsync(default));
                await Open().FlushAsync(default);
                var sent = _server.Requests.Select(r => JsonNode.Parse(r.Body)!).ToArray();
                Assert.That(sent.Length, Is.EqualTo(10));
                Assert.That(sent.Take(6).All(item => JsonNode.DeepEquals(item, sent[0])), Is.True);
                Assert.That(sent.Skip(5).Select(item => Guid.Parse((string)item["idempotencyKey"]!)),
                    Is.Unique);
                Assert.That((string?)sent[5]["kind"], Is.EqualTo("session_start"));
                Assert.That((string?)sent[6]["kind"], Is.EqualTo("mission_complete"));
                Assert.That((string?)sent[7]["kind"], Is.EqualTo("practice_return"));
                Assert.That((string?)sent[7]["payload"]!["assignmentId"], Is.EqualTo(assignment.ToString()));
                Assert.That(_server.Requests[8].Path, Does.EndWith("/log_client_error"));
                Assert.That((string?)sent[8]["message"], Is.EqualTo("NETWORK"));
                Assert.That((string?)sent[9]["kind"], Is.EqualTo("session_end"));
                Assert.That((int)sent[9]["payload"]!["durationSeconds"]!, Is.EqualTo(43));
                Assert.That((string?)sent[9]["payload"]!["sessionId"],
                    Is.EqualTo((string?)sent[5]["payload"]!["sessionId"]));
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }

        [Test]
        public void InvalidKeyNeverReachesTransport()
        {
            var error = Assert.ThrowsAsync<BackendException>(() =>
                _client.FinishAttemptAsync(new("attempt", Guid.Empty.ToString()), default))!;
            Assert.That(error.Code, Is.EqualTo("VALIDATION_FAILED"));
            Assert.That(_server.Requests, Is.Empty);
        }

        [Test]
        public async Task RetriesKeepOriginalIntent()
        {
            foreach (int status in new[] { 0, 503, 502, 200 })
                _server.Responses.Enqueue((status, Example("attempt-start.response")));
            var request = new StartAttemptRequest("assignment", false, Guid.NewGuid().ToString());
            await _client.StartAttemptAsync(request, default);
            Assert.That(_seconds, Is.EqualTo(new[] { 1, 2, 4 }));
            Assert.That(_server.Requests.Distinct().Single().Key, Is.EqualTo(request.IdempotencyKey));
        }

        [TestCase(503, "INTERNAL")]
        [TestCase(0, "NETWORK")]
        [TestCase(-1, "TIMEOUT")]
        public void StopsAfterThreeRetries(int status, string code)
        {
            for (int i = 0; i < 4; i++)
                _server.Responses.Enqueue((status, "bad gateway"));
            var error = Assert.ThrowsAsync<BackendException>(() => Create(50).GetMissionsAsync(new(), default))!;
            Assert.That(error.Code, Is.EqualTo(code));
            Assert.That(_server.Requests, Has.Count.EqualTo(4));
        }

        [Test]
        public void CancellationDoesNotRetry()
        {
            using var source = new CancellationTokenSource();
            _server.Responses.Enqueue((-1, ""));
            var task = _client.GetMissionsAsync(new(), source.Token);
            source.Cancel();
            Assert.CatchAsync<OperationCanceledException>(() => task);
            Assert.That(_seconds, Is.Empty);
        }

        [TestCase(true)]
        [TestCase(false)]
        public async Task RefreshAndReplay(bool expired)
        {
            if (expired)
                _store.Save(_store.Load()! with { ExpiresAt = "2000-01-01T00:00:00Z" });
            else
                _server.Responses.Enqueue((401, "{}"));
            _server.Responses.Enqueue((200, "{\"access_token\":\"new\",\"refresh_token\":\"rotated\",\"expires_in\":3600}"));
            _server.Responses.Enqueue((200, Example("attempt-finish.response")));
            await _client.FinishAttemptAsync(new("attempt", Guid.NewGuid().ToString()), default);
            var refresh = _server.Requests[^2];
            Assert.That(refresh.Path, Is.EqualTo("/auth/v1/token?grant_type=refresh_token"));
            Assert.That(refresh.Auth, Is.Null);
            Assert.That(refresh.Body, Is.EqualTo("{\"refresh_token\":\"refresh\"}"));
            Assert.That(_store.Load()!.RefreshToken, Is.EqualTo("rotated"));
            Assert.That(_server.Requests.Last().Auth, Is.EqualTo("Bearer new"));
            if (!expired)
                Assert.That(_server.Requests.First().Body, Is.EqualTo(_server.Requests.Last().Body));
        }

        [Test]
        public void InvalidRefreshClearsSession()
        {
            _server.Responses.Enqueue((401, "{}"));
            _server.Responses.Enqueue((400, "{}"));
            var error = Assert.ThrowsAsync<BackendException>(() => _client.GetMissionsAsync(new(), default))!;
            Assert.That(error.Code, Is.EqualTo("UNAUTHENTICATED"));
            Assert.That(_store.Load(), Is.Null);
        }

        [TestCase(403, "", "FORBIDDEN")]
        [TestCase(426, "update", "CLIENT_OUTDATED")]
        [TestCase(429, "{}", "RATE_LIMITED")]
        [TestCase(200, "malformed", "INTERNAL")]
        [TestCase(200, "{\"minClientVersion\":\"0.10.0\"}", "CLIENT_OUTDATED")]
        public void MapsHttpAndVersion(int status, string body, string code)
        {
            _server.Responses.Enqueue((status, body));
            var error = Assert.ThrowsAsync<BackendException>(() => _client.GetAppConfigAsync(new(), default))!;
            Assert.That(error.Code, Is.EqualTo(code));
            Assert.That(_seconds, Is.Empty);
        }

        [Test]
        public void LoginRejectsOldClientBeforeSaving()
        {
            _store.Clear();
            _server.Responses.Enqueue((200, Example("auth-login.response").Replace("0.1.0", "0.2.0")));
            var error = Assert.ThrowsAsync<BackendException>(() => _client.LoginAsync(new("user", "", "0.1.0"), default))!;
            Assert.That(error.Code, Is.EqualTo("CLIENT_OUTDATED"));
            Assert.That(_store.Load(), Is.Null);
        }

        [Test]
        public void MismatchedCombatVersionStopsReplay()
        {
            _server.Responses.Enqueue((200, Example("attempt-start.response").Replace("1.1.0", "2.0.0")));
            var error = Assert.ThrowsAsync<BackendException>(() =>
                _client.StartAttemptAsync(new("assignment", false, Guid.NewGuid().ToString()), default))!;
            Assert.That(error.Code, Is.EqualTo("CONFIG_MISMATCH"));
        }

        [Test]
        public void InvalidLoginDoesNotRefresh()
        {
            _server.Responses.Enqueue((401, Example("errors/invalid-credentials")));
            var error = Assert.ThrowsAsync<BackendException>(() => _client.LoginAsync(new("user", "", "0.1.0"), default))!;
            Assert.That(error.Code, Is.EqualTo("INVALID_CREDENTIALS"));
            Assert.That(_server.Requests, Has.Count.EqualTo(1));
        }

        [Test]
        public void MapsPostgrestAndEdgeDetails()
        {
            _server.Responses.Enqueue((400, JsonSerializer.Serialize(new
            {
                code = "P0001",
                message = "VERSION_CONFLICT",
                details = "{\"expectedVersion\":2}"
            })));
            var rpc = Assert.ThrowsAsync<BackendException>(() => _client.GetIslandAsync(new("id"), default))!;
            Assert.That(rpc.Code, Is.EqualTo("VERSION_CONFLICT"));
            Assert.That(rpc.DetailsJson, Is.EqualTo("{\"expectedVersion\":2}"));
            _server.Responses.Enqueue((409, Example("errors/seq-gap")));
            var edge = Assert.ThrowsAsync<BackendException>(() =>
                _client.StartWaveAsync(new("id", 1, Array.Empty<DeploymentCommand>(), Guid.NewGuid().ToString()), default))!;
            Assert.That(edge.Code, Is.EqualTo("SEQ_GAP"));
            Assert.That(edge.HttpStatus, Is.EqualTo(409));
            Assert.That(edge.DetailsJson, Is.EqualTo("{\"expectedSeq\":3}"));
        }
    }
}
