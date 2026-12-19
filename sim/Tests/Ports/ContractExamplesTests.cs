using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using DaoTriThuc.Application.Ports;
using NUnit.Framework;

namespace DaoTriThuc.Tests.Ports
{
    public sealed class ContractExamplesTests
    {
        private static readonly IReadOnlyDictionary<string, string> _endpoints =
            new Dictionary<string, string>
            {
                ["auth-login"] = nameof(IBackendClient.LoginAsync),
                ["get_app_config"] = nameof(IBackendClient.GetAppConfigAsync),
                ["get_region_snapshot"] = nameof(IBackendClient.GetRegionSnapshotAsync),
                ["get_island"] = nameof(IBackendClient.GetIslandAsync),
                ["get_missions"] = nameof(IBackendClient.GetMissionsAsync),
                ["get_wallet"] = nameof(IBackendClient.GetWalletAsync),
                ["get_contest_board"] = nameof(IBackendClient.GetContestBoardAsync),
                ["attempt-start"] = nameof(IBackendClient.StartAttemptAsync),
                ["get-attempt-state"] = nameof(IBackendClient.GetAttemptStateAsync),
                ["answer-submit"] = nameof(IBackendClient.SubmitAnswerAsync),
                ["wave-start"] = nameof(IBackendClient.StartWaveAsync),
                ["wave-checkpoint"] = nameof(IBackendClient.ReportWaveAsync),
                ["attempt-finish"] = nameof(IBackendClient.FinishAttemptAsync),
                ["island_command"] = nameof(IBackendClient.IslandCommandAsync),
                ["log_client_error"] = nameof(IBackendClient.LogClientErrorAsync),
                ["log_pilot_event"] = nameof(IBackendClient.LogPilotEventAsync)
            };

        // These fields are omitted when absent. Other nullable fields must keep their explicit JSON null.
        private static readonly IReadOnlyDictionary<Type, string[]> _omittable =
            new Dictionary<Type, string[]>
            {
                [typeof(LogClientErrorRequest)] = new[] { "idempotencyKey" },
                [typeof(LogPilotEventRequest)] = new[] { "idempotencyKey" },
                [typeof(Answer)] = new[] { "optionId", "value", "text" },
                [typeof(DeploymentCommand)] = new[] { "slotId", "towerType", "squadId", "squadType", "rallyPointId" },
                [typeof(SubmitAnswerResponse)] = new[] { "correctAnswerDisplay" },
                [typeof(GetIslandResponse)] = new[] { "balance" },
                [typeof(IslandCommand)] = new[] { "type", "cell", "rotation", "buildingId", "placements", "name" },
                [typeof(BackendError)] = new[] { "details" }
            };

        private static IEnumerable<string> Examples()
        {
            string root = ExamplesRoot();
            var required = _endpoints.Keys.SelectMany(endpoint =>
                new[] { endpoint + ".request.json", endpoint + ".response.json" });
            var discovered = Directory.EnumerateFiles(root, "*.json", SearchOption.AllDirectories)
                .Select(file => Path.GetRelativePath(root, file))
                // Teacher-web examples (web/) have no game client endpoint.
                .Where(path => !path.StartsWith("web" + Path.DirectorySeparatorChar, StringComparison.Ordinal));
            return required.Union(discovered).OrderBy(path => path, StringComparer.Ordinal);
        }

        [TestCaseSource(nameof(Examples))]
        public void ExampleRoundTripsWithoutLosingOrAddingFields(string path)
        {
            var options = new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
                TypeInfoResolver = new DefaultJsonTypeInfoResolver { Modifiers = { OmitAbsentProperties } }
            };
            Type dto = ExampleType(path);
            string json = File.ReadAllText(Path.Combine(ExamplesRoot(), path));
            var decoded = JsonSerializer.Deserialize(json, dto, options);
            Assert.That(decoded, Is.Not.Null, path);
            var encoded = JsonSerializer.SerializeToNode(decoded, dto, options);
            Assert.That(JsonNode.DeepEquals(JsonNode.Parse(json), encoded), Is.True, $"{path}: {encoded}");
        }

        [Test]
        public void EveryPortMethodHasAnExamplePairAndThereAreAtLeastThreeErrors()
        {
            Assert.That(_endpoints.Values, Is.EquivalentTo(typeof(IBackendClient).GetMethods().Select(m => m.Name)));
            Assert.That(Directory.GetFiles(Path.Combine(ExamplesRoot(), "errors"), "*.json").Length,
                Is.GreaterThanOrEqualTo(3));
        }

        [Test]
        public void SessionStoreSupportsReplacingAndClearingTokens()
        {
            ISessionStore store = new InMemorySessionStore();
            var session = new SessionTokens("test-access", "test-refresh", "2026-11-28T09:00:00Z");
            var renewed = session with { AccessToken = "new-test-access" };
            Assert.That(store.Load(), Is.Null);
            store.Save(session);
            Assert.That(store.Load(), Is.EqualTo(session));
            store.Save(renewed);
            Assert.That(store.Load(), Is.EqualTo(renewed));
            store.Clear();
            Assert.That(store.Load(), Is.Null);
        }

        private static Type ExampleType(string path)
        {
            if (Path.GetDirectoryName(path) == "errors")
            {
                return typeof(BackendErrorResponse);
            }

            string[] name = Path.GetFileName(path).Split('.');
            var method = typeof(IBackendClient).GetMethod(_endpoints[name[0]])!;
            return name[^2] switch
            {
                "request" => method.GetParameters()[0].ParameterType,
                "response" => method.ReturnType.GetGenericArguments()[0],
                _ => throw new InvalidDataException(path)
            };
        }

        private static string ExamplesRoot() =>
            Path.Combine(TestPaths.RepositoryRoot(), "content", "examples", "api");

        private static void OmitAbsentProperties(JsonTypeInfo type)
        {
            if (_omittable.TryGetValue(type.Type, out var optional))
            {
                foreach (var property in type.Properties.Where(property => optional.Contains(property.Name)))
                {
                    property.ShouldSerialize = (_, value) => value != null;
                }
            }
        }
    }

    internal static class TestPaths
    {
        internal static string RepositoryRoot()
        {
            for (var directory = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
                directory != null; directory = directory.Parent)
            {
                if (File.Exists(Path.Combine(directory.FullName, "sim", "DaoTriThuc.Sim.sln")))
                {
                    return directory.FullName;
                }
            }

            throw new DirectoryNotFoundException("Could not locate the sim solution.");
        }
    }
}
