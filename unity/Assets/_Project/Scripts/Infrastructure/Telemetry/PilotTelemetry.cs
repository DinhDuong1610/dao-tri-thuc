#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DaoTriThuc.Application.Ports;
using DaoTriThuc.Domain.Common;
using Newtonsoft.Json;

namespace DaoTriThuc.Infrastructure.Telemetry
{
    // One instance per signed-in student. Stop and await flushes before switching users.
    public sealed class PilotTelemetry : ITelemetry
    {
        private sealed class Entry
        {
            public LogPilotEventRequest? Pilot { get; set; }
            public LogClientErrorRequest? Error { get; set; }
        }

        private readonly IBackendClient _backend;
        private readonly IClock _clock;
        private readonly Guid _student;
        private readonly Func<Guid?> _currentStudent;
        private readonly string _path;
        private readonly object _gate = new();
        private readonly SemaphoreSlim _sender = new(1);
        private readonly Queue<Entry> _pending;
        private Guid? _session;
        private long _started;

        public PilotTelemetry(string directory, Guid student, Func<Guid?> currentStudent,
            IBackendClient backend, IClock clock)
        {
            _backend = backend;
            _clock = clock;
            _student = student;
            _currentStudent = currentStudent;
            Directory.CreateDirectory(directory);
            _path = Path.Combine(directory, student.ToString("N") + ".json");
            _pending = File.Exists(_path)
                ? JsonConvert.DeserializeObject<Queue<Entry>>(File.ReadAllText(_path))
                    ?? throw new InvalidDataException()
                : new Queue<Entry>();
        }

        public void StartSession()
        {
            lock (_gate)
            {
                if (_session.HasValue)
                    return;
                var id = Guid.NewGuid();
                Pilot("session_start", new() { ["sessionId"] = id });
                _session = id;
                _started = _clock.UtcNowUnixMs;
            }
        }

        public void EndSession()
        {
            lock (_gate)
            {
                if (!_session.HasValue)
                    return;
                Pilot("session_end", new()
                {
                    ["sessionId"] = _session.Value,
                    ["durationSeconds"] = Math.Clamp((_clock.UtcNowUnixMs - _started) / 1000, 0, 99999999)
                });
                _session = null;
            }
        }

        public void MissionComplete(Guid assignmentId) =>
            Pilot("mission_complete", new() { ["assignmentId"] = assignmentId });

        public void PracticeReturn(Guid assignmentId) =>
            Pilot("practice_return", new() { ["assignmentId"] = assignmentId });

        public void ClientError(string clientVersion, string scene, string errorCode) =>
            Append(new Entry { Error = new(clientVersion, scene, errorCode, "", Guid.NewGuid().ToString()) });

        private void Pilot(string kind, Dictionary<string, object?> payload) =>
            Append(new Entry { Pilot = new(kind, payload, Guid.NewGuid().ToString()) });

        private void Append(Entry entry)
        {
            lock (_gate)
            {
                Save(_pending.Append(entry));
                _pending.Enqueue(entry);
            }
        }

        private void Save(IEnumerable<Entry> entries)
        {
            string temp = _path + ".tmp";
            File.WriteAllText(temp, JsonConvert.SerializeObject(entries));
            if (File.Exists(_path))
                File.Replace(temp, _path, null);
            else
                File.Move(temp, _path);
        }

        public async Task FlushAsync(CancellationToken ct)
        {
            await _sender.WaitAsync(ct);
            try
            {
                while (_currentStudent() == _student)
                {
                    ct.ThrowIfCancellationRequested();
                    Entry entry;
                    lock (_gate)
                    {
                        if (_pending.Count == 0)
                            return;
                        entry = _pending.Peek();
                    }
                    try
                    {
                        if (entry.Pilot != null)
                            await _backend.LogPilotEventAsync(entry.Pilot, ct);
                        else
                            await _backend.LogClientErrorAsync(entry.Error!, ct);
                    }
                    catch (BackendException ex)
                    {
                        if (ex.Code != BackendErrorCodes.ValidationFailed &&
                            ex.Code != BackendErrorCodes.IdempotencyMismatch)
                            return;
                        // A permanently rejected record must not block subsequent events.
                    }
                    lock (_gate)
                    {
                        Save(_pending.Skip(1));
                        _pending.Dequeue();
                    }
                }
            }
            finally
            {
                _sender.Release();
            }
        }
    }
}
