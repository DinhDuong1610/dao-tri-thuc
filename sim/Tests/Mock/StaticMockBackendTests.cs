using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.Loader;
using System.Threading;
using System.Threading.Tasks;
using DaoTriThuc.Application.Ports;
using DaoTriThuc.Domain.Common;
using DaoTriThuc.Tests.Ports;
using NUnit.Framework;

namespace DaoTriThuc.Tests.Mock
{
    public sealed class StaticMockBackendTests
    {
        private static readonly CancellationToken _ct = CancellationToken.None;

        [Test]
        public async Task StudentCanFinishThreeWavesAndRetryOneRequirement()
        {
            var backend = NewBackend();
            var start = await StartMission(backend);
            string id = start.AttemptId;
            Assert.That(start.RequirementCount, Is.EqualTo(8));
            Assert.That(start.Groups.Select(group => group.Requirements.Count), Is.EqualTo(new[] { 3, 3, 2 }));
            Assert.That(start.State.Phase, Is.EqualTo(AttemptPhases.Questions));

            var original = start.State.PendingQuestion!;
            var wrongRequest = new SubmitAnswerRequest(id, original.QuestionVersionId, new Answer(Text: "0"), "wrong");
            var wrong = await backend.SubmitAnswerAsync(wrongRequest, _ct);
            Assert.That(wrong.RequirementOutcome, Is.EqualTo(RequirementOutcomes.PendingRetry));
            Assert.That(wrong.NextQuestion!.Role, Is.EqualTo(QuestionRoles.Variant));
            Assert.That(wrong.NextQuestion.RequirementId, Is.EqualTo(original.RequirementId));
            Assert.That(wrong.NextQuestion.QuestionVersionId, Is.Not.EqualTo(original.QuestionVersionId));
            Assert.That(wrong.Reinforcement, Is.EqualTo(6));
            Assert.That(await backend.SubmitAnswerAsync(wrongRequest, _ct), Is.EqualTo(wrong));
            var stale = Assert.ThrowsAsync<BackendException>(async () =>
                await backend.SubmitAnswerAsync(wrongRequest with { IdempotencyKey = "stale" }, _ct));
            Assert.That(stale!.Code, Is.EqualTo(BackendErrorCodes.QuestionNotExpected));

            int met = 0;
            int spent = 0;
            for (int wave = 1; wave <= 3; wave++)
            {
                var snapshot = await backend.GetAttemptStateAsync(new GetAttemptStateRequest(id), _ct);
                Assert.That(snapshot.CurrentWave, Is.EqualTo(wave));
                var question = snapshot.PendingQuestion;
                while (question != null)
                {
                    var response = await backend.SubmitAnswerAsync(
                        new SubmitAnswerRequest(id, question.QuestionVersionId, CorrectAnswer(question), $"answer-{met}"), _ct);
                    met++;
                    Assert.That(response.RequirementOutcome,
                        Is.EqualTo(met == 1 ? RequirementOutcomes.AfterRetry : RequirementOutcomes.FirstTry));
                    Assert.That(response.ReinforcementGranted, Is.EqualTo(2));
                    Assert.That(response.Reinforcement, Is.EqualTo(6 + 2 * met - spent));
                    Assert.That(response.Phase,
                        Is.EqualTo(response.NextQuestion == null ? AttemptPhases.Deploying : AttemptPhases.Questions));
                    question = response.NextQuestion;
                }

                if (wave == 1)
                {
                    var overBudget = Enumerable.Range(1, 4)
                        .Select(slot => new DeploymentCommand(slot, DeploymentKinds.Place, slot, "cannon")).ToArray();
                    var error = Assert.ThrowsAsync<BackendException>(async () =>
                        await backend.StartWaveAsync(new StartWaveRequest(id, wave, overBudget, "too-expensive"), _ct));
                    Assert.That(error!.Code, Is.EqualTo(BackendErrorCodes.InsufficientReinforcement));
                    var unchanged = await backend.GetAttemptStateAsync(new GetAttemptStateRequest(id), _ct);
                    Assert.That(unchanged.Units, Is.Empty);
                    Assert.That(unchanged.Phase, Is.EqualTo(AttemptPhases.Deploying));
                    Assert.That(unchanged.Reinforcement, Is.EqualTo(6 + 2 * met));
                }

                var commands = wave switch
                {
                    1 => new[] { new DeploymentCommand(1, "place", 1, "archer"), new DeploymentCommand(2, "upgrade", 1) },
                    2 => new[] { new DeploymentCommand(3, "place", 2, "cannon") },
                    _ => Array.Empty<DeploymentCommand>()
                };
                spent += wave == 1 ? 6 : wave == 2 ? 4 : 0;
                var deployment = new StartWaveRequest(id, wave, commands, $"start-{wave}");
                var started = await backend.StartWaveAsync(deployment, _ct);
                Assert.That(started.Phase, Is.EqualTo(AttemptPhases.WaveRunning));
                Assert.That(started.Reinforcement, Is.EqualTo(6 + 2 * met - spent));
                Assert.That(await backend.StartWaveAsync(deployment with { Commands = commands.ToList() }, _ct),
                    Is.EqualTo(started));

                var checkpoint = await backend.ReportWaveAsync(Checkpoint(id, wave, 10 - wave), _ct);
                Assert.That(checkpoint.Phase, Is.EqualTo(wave == 3 ? AttemptPhases.Result : AttemptPhases.Questions));
                Assert.That(checkpoint.CurrentWave, Is.EqualTo(Math.Min(3, wave + 1)));
            }

            var finish = new FinishAttemptRequest(id, "finish");
            var result = await backend.FinishAttemptAsync(finish, _ct);
            Assert.That(met, Is.EqualTo(8));
            Assert.That(result.Learning.Met, Is.EqualTo(8));
            Assert.That(result.Learning.Passed, Is.True);
            Assert.That(result.Learning.Results.Count(item => item.Outcome == RequirementOutcomes.AfterRetry), Is.EqualTo(1));
            Assert.That(result.Combat, Is.EqualTo(new FinishedCombat(CombatOutcomes.Won, 7)));
            Assert.That(await backend.FinishAttemptAsync(finish, _ct), Is.EqualTo(result));
            Assert.That((await backend.GetAttemptStateAsync(new GetAttemptStateRequest(id), _ct)).State,
                Is.EqualTo(AttemptStatuses.Completed));
        }

        [Test]
        public async Task EarlyLossAllowsRemainingQuestionsWithoutGrantingReinforcement()
        {
            var backend = NewBackend();
            var start = await StartMission(backend);
            string id = start.AttemptId;
            PendingQuestion? question = start.State.PendingQuestion;
            for (int i = 0; question != null; i++)
            {
                var answer = await backend.SubmitAnswerAsync(
                    new SubmitAnswerRequest(id, question.QuestionVersionId, CorrectAnswer(question), $"before-{i}"), _ct);
                question = answer.NextQuestion;
            }

            await backend.StartWaveAsync(new StartWaveRequest(id, 1, Array.Empty<DeploymentCommand>(), "deploy"), _ct);
            var lost = await backend.ReportWaveAsync(Checkpoint(id, 1, 0), _ct);
            Assert.That(lost.CombatOutcome, Is.EqualTo(CombatOutcomes.Lost));
            Assert.That(lost.Phase, Is.EqualTo(AttemptPhases.Review));
            question = (await backend.GetAttemptStateAsync(new GetAttemptStateRequest(id), _ct)).PendingQuestion;
            int reviewCount = 0;
            while (question != null)
            {
                var answer = await backend.SubmitAnswerAsync(
                    new SubmitAnswerRequest(id, question.QuestionVersionId, CorrectAnswer(question), $"review-{reviewCount}"), _ct);
                Assert.That(answer.ReinforcementGranted, Is.Zero);
                Assert.That(answer.Reinforcement, Is.EqualTo(12));
                question = answer.NextQuestion;
                reviewCount++;
            }

            Assert.That(reviewCount, Is.EqualTo(5));
            var result = await backend.FinishAttemptAsync(new FinishAttemptRequest(id, "finish"), _ct);
            Assert.That(result.Learning.Passed, Is.True);
        }

        [Test]
        public async Task CancelledLatencyDoesNotConsumeInjectedFailure()
        {
            var backend = NewBackend();
            var type = backend.GetType();
            var latency = type.GetProperty("SimulatedLatencyMs")!;
            latency.SetValue(backend, 10000);
            type.GetMethod("FailNextCall")!.Invoke(backend, new object[] { BackendErrorCodes.Internal });
            using var cancellation = new CancellationTokenSource();
            var pending = backend.GetAppConfigAsync(new GetAppConfigRequest(), cancellation.Token);
            Assert.That(pending.IsCompleted, Is.False);
            cancellation.Cancel();
            Assert.CatchAsync<OperationCanceledException>(async () => await pending);

            latency.SetValue(backend, 0);
            var error = Assert.ThrowsAsync<BackendException>(async () =>
                await backend.GetAppConfigAsync(new GetAppConfigRequest(), _ct));
            Assert.That(error!.Code, Is.EqualTo(BackendErrorCodes.Internal));
            Assert.That(error.HttpStatus, Is.EqualTo(500));
            Assert.That((await backend.GetAppConfigAsync(new GetAppConfigRequest(), _ct)).PollIntervalSeconds, Is.EqualTo(4));
        }

        [Test]
        public async Task IslandCommandReplaysAndRejectsDifferentPayloadWithSameKey()
        {
            var backend = NewBackend();
            var login = await backend.LoginAsync(new LoginRequest("lam.van", "4821", "0.1.0"), _ct);
            var island = await backend.GetIslandAsync(new GetIslandRequest(login.Student.Id), _ct);
            var build = new IslandCommandRequest("build", island.LayoutVersion,
                new IslandCommand("build", Type: "workshop", Cell: new[] { 4, 1 }, Rotation: 0));
            var result = await backend.IslandCommandAsync(build, _ct);
            var replay = await backend.IslandCommandAsync(build with { Command = build.Command with { Cell = new[] { 4, 1 } } }, _ct);
            Assert.That(replay, Is.EqualTo(result));
            Assert.That(result.Island.LayoutVersion, Is.EqualTo(island.LayoutVersion + 1));
            Assert.That(result.Balance, Is.EqualTo(island.Balance - 10));
            var error = Assert.ThrowsAsync<BackendException>(async () => await backend.IslandCommandAsync(
                build with { Command = build.Command with { Cell = new[] { 4, 2 } } }, _ct));
            Assert.That(error!.Code, Is.EqualTo(BackendErrorCodes.IdempotencyMismatch));
            Assert.That((await backend.GetWalletAsync(new GetWalletRequest(10), _ct)).Entries.Count, Is.EqualTo(1));
        }

        [Test]
        public void KeyFactoryProducesDeterministicUuidV4s()
        {
            IIdempotencyKeyFactory MakeFactory() => (IIdempotencyKeyFactory)Activator.CreateInstance(
                MockType("MockIdempotencyKeyFactory"), new XorShift32Random(17))!;

            var first = MakeFactory();
            var second = MakeFactory();
            var keys = Enumerable.Range(0, 12).Select(_ => first.NewKey()).ToArray();
            Assert.That(keys, Is.EqualTo(Enumerable.Range(0, keys.Length).Select(_ => second.NewKey()).ToArray()));
            Assert.That(keys.Distinct().Count(), Is.EqualTo(keys.Length));
            foreach (string key in keys)
            {
                Assert.That(Guid.TryParseExact(key, "D", out _), Is.True);
                Assert.That(key[14], Is.EqualTo('4'));
                Assert.That("89ab", Does.Contain(key[19].ToString()));
            }
        }

        private static IBackendClient NewBackend() => (IBackendClient)Activator.CreateInstance(MockType("StaticMockBackend"))!;

        private static Type MockType(string name)
        {
            // The solution builds the mock independently so this test project only references the port.
            string configuration = new DirectoryInfo(TestContext.CurrentContext.TestDirectory).Parent!.Name;
            string assemblyPath = Path.Combine(TestPaths.RepositoryRoot(), "sim", "InfrastructureMock", "bin",
                configuration, "netstandard2.1", "DaoTriThuc.Infrastructure.Mock.dll");
            return AssemblyLoadContext.Default.LoadFromAssemblyPath(assemblyPath)
                .GetType("DaoTriThuc.Infrastructure.Mock." + name, throwOnError: true)!;
        }

        private static async Task<StartAttemptResponse> StartMission(IBackendClient backend)
        {
            var login = await backend.LoginAsync(new LoginRequest("lam.van", "4821", "0.1.0"), _ct);
            var region = await backend.GetRegionSnapshotAsync(new GetRegionSnapshotRequest(0), _ct);
            var island = await backend.GetIslandAsync(new GetIslandRequest(region.Me.StudentId), _ct);
            Assert.That(region.Islands.Count, Is.EqualTo(6));
            Assert.That(island.IslandId, Is.EqualTo(login.Student.IslandId));

            var mission = (await backend.GetMissionsAsync(new GetMissionsRequest(), _ct)).Items.Single();
            var request = new StartAttemptRequest(mission.AssignmentId, false, "attempt");
            var attempt = await backend.StartAttemptAsync(request, _ct);
            var resumed = await backend.StartAttemptAsync(request with { IdempotencyKey = "resume" }, _ct);
            Assert.That(resumed.Resumed, Is.True);
            Assert.That(resumed.AttemptId, Is.EqualTo(attempt.AttemptId));
            return attempt;
        }

        private static Answer CorrectAnswer(PendingQuestion question) => question.Kind switch
        {
            QuestionKinds.SingleChoice => new Answer(OptionId: question.Options![0].Id),
            QuestionKinds.TrueFalse => new Answer(Value: true),
            _ => new Answer(Text: (int.Parse(question.CodeBlock!.Split('(', ' ')[1], CultureInfo.InvariantCulture) * 2)
                .ToString(CultureInfo.InvariantCulture))
        };

        private static ReportWaveRequest Checkpoint(string id, int wave, int hp) =>
            new ReportWaveRequest(id, wave, hp, new LeakedEnemies(0, 0, 0), 12, "test-hash", $"report-{wave}");
    }
}
