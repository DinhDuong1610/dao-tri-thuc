using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DaoTriThuc.Application.Ports;
using DaoTriThuc.Domain.Common;
using DaoTriThuc.Presentation.App;
using DaoTriThuc.Infrastructure.Supabase;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace DaoTriThuc.Tests.EditMode
{
    public sealed class PilotFlowTests
    {
        sealed class Recorder : ITelemetry, IClock
        {
            public long UtcNowUnixMs { get; set; }
            public readonly List<string> Events = new();
            public readonly List<LogPilotEventRequest> Requests = new();
            public void Write(LogPilotEventRequest request)
            {
                Requests.Add(request);
                Events.Add(request.Kind);
            }
            public void StartSession() => Events.Add("session_start");
            public void EndSession() => Events.Add("session_end");
            public void MissionComplete(Guid id) => Events.Add("mission_complete");
            public void PracticeReturn(Guid id) => Events.Add("practice_return");
            public void ClientError(string version, string scene, string code) => Events.Add(code);
            public Task FlushAsync(CancellationToken ct) => Task.CompletedTask;
        }

        [Test]
        public async Task ConfirmedRoundAndPracticeAreRecordedOnce()
        {
            var log = new Recorder();
            var flow = new PilotFlow(log, log, log.Write, log.FlushAsync);
            string assignment = Guid.NewGuid().ToString();
            string attempt = Guid.NewGuid().ToString();
            string practice = Guid.NewGuid().ToString();
            flow.StartSession();
            flow.StartSession();
            flow.Started(attempt, assignment, "mission", false);
            flow.Error("SCR-PVE", "NETWORK");
            flow.Reconnected();
            flow.Started(attempt, assignment, "mission", true);
            flow.Finished(attempt, assignment, true);
            flow.Finished(attempt, assignment, true);
            flow.Started(practice, assignment, "practice", false);
            flow.Started(practice, assignment, "practice", false);
            flow.Finished(practice, assignment, false);
            log.UtcNowUnixMs = 42500;
            await flow.EndSession();
            await flow.EndSession();
            CollectionAssert.AreEqual(new[] { "session_start", "attempt_start", "NETWORK", "reconnect",
                "attempt_end", "mission_complete", "attempt_start", "practice_return", "attempt_end",
                "session_end" }, log.Events);
            Assert.That(log.Requests.Select(r => r.IdempotencyKey).Distinct().Count(), Is.EqualTo(log.Requests.Count));
            Assert.That(log.Requests[2].Payload["sessionId"], Is.EqualTo(log.Requests[0].Payload["sessionId"]));
            Assert.That(log.Requests.Last().Payload["sessionId"], Is.EqualTo(log.Requests[0].Payload["sessionId"]));
            Assert.That(log.Requests.Last().Payload["durationSeconds"], Is.EqualTo(42L));
            Assert.That(log.Requests[3].Payload["attemptId"], Is.EqualTo(Guid.Parse(attempt)));
        }

        [Test]
        public async Task StorageFailureDoesNotStopPlayOrLogout()
        {
            var log = new Recorder();
            var flow = new PilotFlow(log, log, _ => throw new IOException(), _ => Task.FromException(new IOException()));
            flow.StartSession();
            flow.Started(Guid.NewGuid().ToString(), Guid.NewGuid().ToString(), "practice", true);
            flow.Error("SCR-REGION", "NETWORK");
            await flow.EndSession();
            CollectionAssert.AreEqual(new[] { "NETWORK" }, log.Events);
        }

        sealed class LocalTransport : IHttpTransport
        {
            public readonly List<JObject> Sent = new();
            public Task<(int Status, string Body)> PostAsync(string url, IReadOnlyDictionary<string, string> headers,
                string json, CancellationToken ct)
            {
                Sent.Add(JObject.Parse(json));
                return Task.FromResult((200, "{}"));
            }
        }

        [Test]
        public async Task RealQueuesReplayOnlyForTheirOwnerAndSendOnlyErrorCode()
        {
            var transport = new LocalTransport();
            var sessions = new InMemorySessionStore();
            sessions.Save(new SessionTokens("test", "test", "2099-01-01T00:00:00Z"));
            var api = new SupabaseBackendClient("https://example.invalid", "test", "0.1.0", transport, sessions);
            string folder = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            var owner = Guid.NewGuid();
            var current = Guid.NewGuid();
            try
            {
                var offline = PilotFlow.Create(folder, owner, () => current, api);
                offline.StartSession();
                offline.Error("SCR-ISLAND", "NETWORK");
                await offline.EndSession();
                Assert.That(transport.Sent, Is.Empty);
                current = owner;
                var online = PilotFlow.Create(folder, owner, () => current, api);
                online.StartSession();
                string attempt = Guid.NewGuid().ToString();
                string lesson = Guid.NewGuid().ToString();
                online.Started(attempt, lesson, "mission", false);
                online.Finished(attempt, lesson, true);
                await online.EndSession();
                CollectionAssert.AreEqual(new[] { "session_start", "session_end", "session_start", "NETWORK",
                    "attempt_start", "attempt_end", "mission_complete", "session_end" },
                    transport.Sent.Select(row => (string)(row["kind"] ?? row["message"])));
                Assert.That((string)transport.Sent[3]["stack"], Is.Empty);
                Assert.That(transport.Sent.All(row => Guid.TryParse((string)row["idempotencyKey"], out _)), Is.True);
            }
            finally
            {
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [TestCase(0, true, 10, "ready")]
        [TestCase(0, true, 9, "short")]
        [TestCase(1, false, 0, "limit")]
        [TestCase(0, false, 0, "locked")]
        public void BuildStatusUsesLimitThenPrerequisitesThenBalance(int owned, bool unlocked, int balance, string expected)
        {
            Assert.That(GameApp.BuildStatus(owned, 1, unlocked, balance, 10), Is.EqualTo(expected));
        }
    }
}
