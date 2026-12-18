using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DaoTriThuc.Application.Ports;
using DaoTriThuc.Domain.Common;
using DaoTriThuc.Infrastructure.Telemetry;
using Newtonsoft.Json;

namespace DaoTriThuc.Presentation.App
{
    // The port does not expose its session ID. Keep all events sharing that ID together.
    public sealed class PilotFlow
    {
        readonly ITelemetry pilot;
        readonly Action<LogPilotEventRequest> enqueue;
        readonly Func<CancellationToken, Task> flush;
        readonly IClock clock;
        readonly CancellationTokenSource stop = new();
        readonly HashSet<Guid> finished = new();
        readonly HashSet<Guid> started = new();
        readonly HashSet<Guid> completed = new();
        Task sending = Task.CompletedTask;
        Guid sessionId;
        long since;
        bool dirty;

        public PilotFlow(ITelemetry pilot, IClock clock, Action<LogPilotEventRequest> enqueue,
            Func<CancellationToken, Task> flush)
        {
            this.pilot = pilot;
            this.clock = clock;
            this.enqueue = enqueue;
            this.flush = flush;
        }

        public static PilotFlow Create(string directory, Guid student, Func<Guid?> current, IBackendClient api)
        {
            var clock = new UtcClock();
            var pilot = new PilotTelemetry(directory, student, current, api, clock);
            var path = Path.Combine(directory, student.ToString("N") + ".flow.json");
            var pending = File.Exists(path)
                ? JsonConvert.DeserializeObject<Queue<LogPilotEventRequest>>(File.ReadAllText(path))
                    ?? throw new InvalidDataException()
                : new Queue<LogPilotEventRequest>();

            void Save(IEnumerable<LogPilotEventRequest> entries)
            {
                string temp = path + ".tmp";
                File.WriteAllText(temp, JsonConvert.SerializeObject(entries));
                if (File.Exists(path)) File.Replace(temp, path, null);
                else File.Move(temp, path);
            }

            void Append(LogPilotEventRequest request)
            {
                Save(pending.Append(request));
                pending.Enqueue(request);
            }

            async Task Send(CancellationToken ct)
            {
                while (current() == student && pending.Count > 0)
                {
                    ct.ThrowIfCancellationRequested();
                    try { await api.LogPilotEventAsync(pending.Peek(), ct); }
                    catch (BackendException e) when (e.Code == BackendErrorCodes.ValidationFailed ||
                        e.Code == BackendErrorCodes.IdempotencyMismatch) { }
                    Save(pending.Skip(1));
                    pending.Dequeue();
                }
            }
            return new PilotFlow(pilot, clock, Append, Send);
        }

        sealed class UtcClock : IClock
        {
            public long UtcNowUnixMs => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        }

        void Record(Action write)
        {
            if (stop.IsCancellationRequested) return;
            try { write(); }
            catch (Exception) { return; } // Optional diagnostics must never interrupt gameplay.
            Retry();
        }

        public void Retry()
        {
            if (stop.IsCancellationRequested) return;
            dirty = true;
            if (sending.IsCompleted) sending = Drain();
        }

        async Task Drain()
        {
            try
            {
                while (dirty && !stop.IsCancellationRequested)
                {
                    dirty = false;
                    await flush(stop.Token);
                    await pilot.FlushAsync(stop.Token);
                }
            }
            catch (Exception) { } // Durable queues retry on reconnect or the next minute.
        }

        void Event(string kind, string field, Guid id, long? duration = null)
        {
            var payload = new Dictionary<string, object> { [field] = id };
            if (duration.HasValue) payload["durationSeconds"] = duration.Value;
            Record(() => enqueue(new LogPilotEventRequest(kind, payload, Guid.NewGuid().ToString())));
        }

        public void StartSession()
        {
            if (sessionId != Guid.Empty) return;
            sessionId = Guid.NewGuid();
            since = clock.UtcNowUnixMs;
            Event("session_start", "sessionId", sessionId);
        }

        public void Reconnected() => Event("reconnect", "sessionId", sessionId);

        public void Started(string attempt, string assignment, string mode, bool resumed)
        {
            if (resumed || !Guid.TryParse(attempt, out var id) || !started.Add(id)) return;
            Event("attempt_start", "attemptId", id);
            if (mode == "practice" && Guid.TryParse(assignment, out var lesson))
                Record(() => pilot.PracticeReturn(lesson));
        }

        public void Finished(string attempt, string assignment, bool firstPass)
        {
            if (!Guid.TryParse(attempt, out var id) || !finished.Add(id)) return;
            Event("attempt_end", "attemptId", id);
            if (firstPass && Guid.TryParse(assignment, out var lesson) && completed.Add(lesson))
                Record(() => pilot.MissionComplete(lesson));
        }

        public void Error(string scene, string code) =>
            Record(() => pilot.ClientError(GameApp.ClientVersion, scene, code));

        public async Task EndSession(bool quit = false)
        {
            if (sessionId == Guid.Empty) return;
            Event("session_end", "sessionId", sessionId,
                Math.Clamp((clock.UtcNowUnixMs - since) / 1000, 0, 99999999));
            sessionId = Guid.Empty;
            if (quit) stop.Cancel();
            else stop.CancelAfter(1500);
            await sending;
            stop.Cancel();
            stop.Dispose();
        }
    }
}
