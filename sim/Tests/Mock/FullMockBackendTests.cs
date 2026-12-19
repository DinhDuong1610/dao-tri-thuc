using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using DaoTriThuc.Application.Ports;
using DaoTriThuc.Domain.Combat.Core;
using DaoTriThuc.Domain.Common;
using DaoTriThuc.Domain.Island;
using DaoTriThuc.Infrastructure.Mock;
using DaoTriThuc.Tests.Ports;
using NUnit.Framework;
using IslandCommand = DaoTriThuc.Application.Ports.IslandCommand;

namespace DaoTriThuc.Tests.Mock
{
    public sealed class FullMockBackendTests
    {
        private sealed class Clock : IClock
        {
            public long UtcNowUnixMs { get; set; }
        }

        private readonly Clock _clock = new Clock();
        private FullMockBackend _backend = null!;
        private CombatConfig _combat = null!;
        private IslandRules _rules = null!;
        private MissionItem _mission = null!;
        private MissionItem _contest = null!;
        private string _student = null!;
        private static string Key() => Guid.NewGuid().ToString();

        [SetUp]
        public async Task Setup()
        {
            string root = Path.Combine(TestPaths.RepositoryRoot(), "content");
            string combat = File.ReadAllText(Path.Combine(root, "config", "combat.json"));
            _combat = CombatConfig.Parse(combat);
            _rules = IslandRules.Parse(File.ReadAllText(Path.Combine(root, "config", "island.json")), combat);
            _clock.UtcNowUnixMs = 0;
            _backend = new FullMockBackend(root, _clock);
            _student = (await _backend.LoginAsync(new LoginRequest("demo", "1234", "0.1.0"), default)).Student.Id;
            var missions = await _backend.GetMissionsAsync(new GetMissionsRequest(), default);
            _mission = missions.Items.Single(x => x.Kind == "mission");
            _contest = missions.Items.Single(x => x.Kind == "contest");
        }

        private Task<StartAttemptResponse> Start(MissionItem item, bool practice = false) =>
            _backend.StartAttemptAsync(new StartAttemptRequest(item.AssignmentId, practice, Key()), default);
        private Task<AttemptState> State(string id) => _backend.GetAttemptStateAsync(new GetAttemptStateRequest(id), default);
        private Task<GetIslandResponse> Island() => _backend.GetIslandAsync(new GetIslandRequest(_student), default);

        private static void Error(string code, Func<Task> action) =>
            Assert.That(Assert.ThrowsAsync<BackendException>(async () => await action())!.Code, Is.EqualTo(code));

        private async Task AnswerGroup(string id)
        {
            string[] answers = { "6", "5", "5", "4.0", "3", "1", "8", "14" };
            var state = await State(id);
            int n = state.Results.Count;
            var q = state.PendingQuestion;
            while (q != null)
            {
                var answer = q.Kind switch
                {
                    "singleChoice" => new Answer(OptionId: "a"),
                    "trueFalse" => new Answer(Value: true),
                    _ => new Answer(Text: answers[n])
                };
                var request = new SubmitAnswerRequest(id, q.QuestionVersionId, answer, Key());
                var result = await _backend.SubmitAnswerAsync(request, default);
                Assert.That(result.Correct, Is.True);
                Assert.That(await _backend.SubmitAnswerAsync(request, default), Is.EqualTo(result));
                if (state.Phase == "review") Assert.That(result.ReinforcementGranted, Is.Zero);
                q = result.NextQuestion;
                n++;
            }
        }

        private static DeploymentCommand[] Plan(int wave) => wave switch
        {
            1 => new[] { new DeploymentCommand(1, "placeTower", 1, "bolt_tower"),
                new DeploymentCommand(2, "placeTower", 5, "cannon_tower"),
                new DeploymentCommand(3, "buySquad", SquadId: 1, SquadType: "guard_squad"),
                new DeploymentCommand(4, "setRally", SquadId: 1, RallyPointId: 3) },
            2 => new[] { new DeploymentCommand(5, "placeTower", 4, "cannon_tower"), new DeploymentCommand(6, "upgradeTower", 5) },
            _ => new[] { new DeploymentCommand(7, "upgradeTower", 4) }
        };

        private ReportWaveRequest Simulate(StartAttemptResponse start, AttemptState state, CombatConfig? config = null)
        {
            var sim = BattleReplay.Restore(start, state, config ?? _combat, _rules);
            Assert.That(sim.TickCount, Is.Zero);
            Assert.That(sim.ReinforcementRemaining, Is.EqualTo(state.Reinforcement));
            while (!sim.IsFinished) sim.Tick();
            var r = sim.GetResult();
            return new ReportWaveRequest(start.AttemptId, state.CurrentWave, r.TownHallHpAfter, r.EnemyKillsByType,
                r.RobotsAliveBySquad, r.LowestStructureHp, sim.TickCount, r.SimHash, Key());
        }

        private async Task<FinishAttemptResponse> Play(StartAttemptResponse start, bool defend)
        {
            string id = start.AttemptId;
            for (int wave = 1; wave <= 3; wave++)
            {
                await AnswerGroup(id);
                var commands = defend ? Plan(wave) : Array.Empty<DeploymentCommand>();
                var deploy = new StartWaveRequest(id, wave, commands, Key());
                var accepted = await _backend.StartWaveAsync(deploy, default);
                Assert.That(await _backend.StartWaveAsync(deploy with { Commands = commands.ToList() }, default), Is.EqualTo(accepted));
                var state = await State(id);
                var report = Simulate(start, state);
                if (wave == 2)
                {
                    _backend.FailNextCall(BackendErrorCodes.Internal);
                    Error("INTERNAL", () => _backend.ReportWaveAsync(report, default));
                    var resumed = await Start(start.Mode is "contest" or "makeup" ? _contest : _mission);
                    Assert.That(resumed.Resumed, Is.True);
                    Assert.That(Simulate(resumed, await State(id)).SimHash, Is.EqualTo(report.SimHash));
                }
                var result = await _backend.ReportWaveAsync(report, default);
                Assert.That(await _backend.ReportWaveAsync(report with { LowestStructureHp = new Dictionary<string, int>(report.LowestStructureHp) }, default), Is.EqualTo(result));
                if (result.CombatOutcome == "lost")
                {
                    await AnswerGroup(id);
                    break;
                }
            }

            var finish = new FinishAttemptRequest(id, Key());
            var response = await _backend.FinishAttemptAsync(finish, default);
            Assert.That(await _backend.FinishAttemptAsync(finish, default), Is.EqualTo(response));
            Assert.That(response.Learning.Met, Is.EqualTo(8));
            Assert.That(response.Combat.Outcome, Is.EqualTo(defend ? "won" : "lost"));
            return response;
        }

        [Test]
        public void SampleDeploymentReplaysWithCurrentCombatRules()
        {
            var options = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
            T Read<T>(string name) => JsonSerializer.Deserialize<T>(File.ReadAllText(Path.Combine(
                TestPaths.RepositoryRoot(), "content", "examples", "api", name + ".json")), options)!;
            var start = Read<StartAttemptResponse>("attempt-start.response");
            var accepted = Read<StartWaveResponse>("wave-start.response");
            var expected = Read<ReportWaveRequest>("wave-checkpoint.request");
            var after = Read<AttemptState>("get-attempt-state.response");
            var state = start.State with
            {
                Phase = "wave_running",
                Reinforcement = accepted.Reinforcement,
                Waves = new[] { accepted.Deployment }
            };
            Assert.That(expected.TownHallHpAfter, Is.EqualTo(after.BaseHp));
            var report = Simulate(start with { ConfigVersion = _combat.ConfigVersion }, state);
            expected = JsonSerializer.Deserialize<ReportWaveRequest>(File.ReadAllText(Path.Combine(
                TestPaths.RepositoryRoot(), "content", "test-vectors", "wave-checkpoint-v2.json")), options)!;
            Assert.That(report.SimHash, Is.EqualTo(expected.SimHash));
            Assert.That(report.Ticks, Is.EqualTo(expected.Ticks));
            Assert.That(report.TownHallHpAfter, Is.EqualTo(expected.TownHallHpAfter));
            Assert.That(report.EnemyKillsByType, Is.EquivalentTo(expected.EnemyKillsByType));
            Assert.That(report.RobotsAliveBySquad, Is.EquivalentTo(expected.RobotsAliveBySquad));
            Assert.That(report.LowestStructureHp, Is.EquivalentTo(expected.LowestStructureHp));
            Assert.That(after.Waves.Single().Commands, Is.EqualTo(accepted.Deployment.Commands));
        }

        [Test]
        public async Task AbandoningARunningWaveLeavesIslandAndWalletUntouched()
        {
            var start = await Start(_mission);
            await AnswerGroup(start.AttemptId);
            await _backend.StartWaveAsync(new StartWaveRequest(start.AttemptId, 1, Plan(1), Key()), default);
            _clock.UtcNowUnixMs += 13 * 3600000L;
            var expired = await State(start.AttemptId);
            Assert.That(expired.State, Is.EqualTo("abandoned"));
            Assert.That(expired.Results.Count, Is.EqualTo(3));
            Assert.That(expired.Reinforcement, Is.Zero);
            Assert.That((await Island()).LayoutVersion, Is.Zero);
            Assert.That((await Island()).Balance, Is.Zero);
            Assert.That((await Start(_mission)).Resumed, Is.False);
        }

        [Test]
        public async Task MakeupDoesNotEnterStandingsAndVisitorsCannotSeeWallet()
        {
            var region = await _backend.GetRegionSnapshotAsync(new GetRegionSnapshotRequest(0), default);
            var visitor = await _backend.GetIslandAsync(new GetIslandRequest(region.Islands.Last().StudentId), default);
            Assert.That(visitor.Balance, Is.Null);
            _backend.OpenContest();
            _backend.CloseContest();
            var start = await Start(_contest);
            Assert.That(start.Mode, Is.EqualTo("makeup"));
            var result = await Play(start, false);
            Assert.That(result.Contest, Is.Null);
            Assert.That(result.Balance, Is.EqualTo(80));
            var board = await _backend.GetContestBoardAsync(new GetContestBoardRequest(_contest.Contest!.ContestId), default);
            Assert.That(board.Rows.Any(x => x.StudentId == _student), Is.False);
        }

        [Test]
        public async Task PracticeRotatesVariantsAndStopsPayingAtDailyLimit()
        {
            await Play(await Start(_mission), true);
            for (int n = 1; n <= 4; n++)
            {
                var start = await Start(_mission, true);
                Assert.That(start.State.PendingQuestion!.Kind, Is.EqualTo(n % 2 == 1 ? "singleChoice" : "trueFalse"));
                var result = await Play(start, false);
                Assert.That(result.Balance, Is.EqualTo(100 + Math.Min(n, 3) * 10));
            }
            _clock.UtcNowUnixMs += 17 * 3600000L;
            var nextDay = await Play(await Start(_mission, true), false);
            Assert.That(nextDay.Balance, Is.EqualTo(140));
        }

        [Test]
        public async Task IslandCommandsUseGroupBCatalogPrices()
        {
            await Play(await Start(_mission), true);
            var island = await Island();
            var built = await _backend.IslandCommandAsync(new IslandCommandRequest(Key(), island.LayoutVersion,
                new IslandCommand("build", "library", new[] { 12, 3 }, 0)), default);
            Assert.That(built.Balance, Is.EqualTo(island.Balance - 70));
            var saved = await Island();
            Assert.That(saved.BuildScore, Is.EqualTo(70));
            Assert.That(saved.Buildings.Single(item => item.Type == "library").Level, Is.EqualTo(1));
        }

        [Test]
        public async Task ReplayUsesIslandSnapshotAndSupportsLegacyContestWithoutHall()
        {
            _backend.OpenContest();
            var start = await Start(_contest);
            await AnswerGroup(start.AttemptId);
            await _backend.StartWaveAsync(new StartWaveRequest(start.AttemptId, 1, Plan(1), Key()), default);
            var state = await State(start.AttemptId);
            var replay = BattleReplay.Restore(start, state, _combat, _rules);
            Assert.That(replay.Layout, Is.Not.SameAs(_combat.StandardLayout));
            var hall = start.Buildings.Single(b => b.Type == "town_hall");
            Assert.That(hall.Cell, Is.EqualTo(new[] { replay.Layout.TownHallCell.Column, replay.Layout.TownHallCell.Row }));
            Assert.That(replay.Structures.Any(s => s.Placement.Type == "town_hall"), Is.False);
            Assert.That(replay.TownHallHp, Is.EqualTo(start.BaseHp));
            var legacy = start with { Buildings = start.Buildings.Where(b => b.Type != "town_hall").ToArray() };
            Assert.That(BattleReplay.Restore(legacy, state, _combat, _rules).Layout, Is.SameAs(_combat.StandardLayout));
        }

        [Test]
        public async Task ContestClosedBeforeFirstCheckpointScoresStartingHealth()
        {
            await Play(await Start(_mission), false);
            _backend.OpenContest();
            var start = await Start(_contest);
            Assert.That(start.BaseHp, Is.EqualTo(_combat.BaseHp / 4));
            _backend.CloseContest();
            var board = await _backend.GetContestBoardAsync(new GetContestBoardRequest(_contest.Contest!.ContestId), default);
            Assert.That(board.Rows.Single(x => x.StudentId == _student).Score, Is.EqualTo(start.BaseHp * 10 / _combat.BaseHp));
        }

        [Test]
        public async Task ContestLossPreservesDamageFromPreviousMission()
        {
            await Play(await Start(_mission), false);
            var before = await Island();
            Assert.That(before.Buildings.Single(b => b.Type == "town_hall").Status, Is.EqualTo("ruined"));
            _backend.OpenContest();
            var contest = await Start(_contest);
            Assert.That(contest.BaseHp, Is.EqualTo(_combat.BaseHp / 4));
            var lost = await Play(contest, false);
            Assert.That(lost.Repair, Is.Empty);
            var after = await Island();
            Assert.That(after.LayoutVersion, Is.EqualTo(before.LayoutVersion));
            Assert.That(after.Buildings.Select(b => (b.Id, b.Status, b.RepairCost)),
                Is.EqualTo(before.Buildings.Select(b => (b.Id, b.Status, b.RepairCost))));
        }

        [Test]
        public async Task MissionConstructionContestPracticeAndRepairShareOneWallet()
        {
            var mission = await Play(await Start(_mission), true);
            Assert.That(mission.Balance, Is.EqualTo(100));
            var island = await Island();
            var built = await _backend.IslandCommandAsync(new IslandCommandRequest(Key(), island.LayoutVersion,
                new IslandCommand("build", "workshop", new[] { 12, 3 }, 0)), default);
            var workshop = built.Island.Buildings.Single(x => x.Type == "workshop");
            var upgraded = await _backend.IslandCommandAsync(new IslandCommandRequest(Key(), built.Island.LayoutVersion,
                new IslandCommand("upgrade", BuildingId: workshop.Id)), default);
            Assert.That(upgraded.Balance, Is.EqualTo(10));
            _backend.OpenContest();
            var contest = await Start(_contest);
            Assert.That(contest.WorkshopPct, Is.EqualTo(30));
            Assert.That(contest.WorkshopLevel, Is.EqualTo(2));
            Assert.That(contest.Buildings.Single(x => x.Id == workshop.Id).Cell, Is.EqualTo(new[] { 12, 3 }));
            var finish = await Play(contest, true);
            Assert.That(finish.Repair, Is.Empty);
            Assert.That((await Island()).LayoutVersion, Is.EqualTo(upgraded.Island.LayoutVersion));
            Assert.That(finish.Contest!.Score, Is.EqualTo(100 + finish.Combat.BaseHp * 10 / _combat.BaseHp));
            Assert.That(finish.Contest.ProvisionalRank, Is.EqualTo(1));
            _backend.CloseContest();
            _backend.CloseContest();
            var board = await _backend.GetContestBoardAsync(new GetContestBoardRequest(_contest.Contest!.ContestId), default);
            Assert.That(board.Rows.Single(x => x.StudentId == _student).Badge, Is.EqualTo("gold"));
            Assert.That(board.Rows.Single(x => x.StudentId == _student).Score, Is.EqualTo(finish.Contest.Score));
            Assert.That((await Island()).Balance, Is.EqualTo(50));
            var practice = await Start(_mission, true);
            Assert.That(practice.WorkshopPct, Is.EqualTo(30));
            Assert.That(practice.State.PendingQuestion!.Role, Is.EqualTo("variant"));
            var loss = await Play(practice, false);
            Assert.That(loss.Balance, Is.EqualTo(60));
            Assert.That(loss.Repair.Sum(x => x.Cost), Is.InRange(1, _combat.Repair.MaxPerAttempt));
            var quote = loss.Repair.First(x => x.Cost > 0);
            var repair = new IslandCommandRequest(Key(), (await Island()).LayoutVersion,
                new IslandCommand("repair", BuildingId: quote.BuildingId));
            var fixedIsland = await _backend.IslandCommandAsync(repair, default);
            Assert.That(await _backend.IslandCommandAsync(repair, default), Is.EqualTo(fixedIsland));
            Assert.That(fixedIsland.Balance, Is.EqualTo(60 - quote.Cost));
            Assert.That(fixedIsland.Island.Buildings.Single(x => x.Id == quote.BuildingId).Status, Is.EqualTo("intact"));
            Assert.That(fixedIsland.Island.BuildScore, Is.EqualTo(90));
            var region = await _backend.GetRegionSnapshotAsync(new GetRegionSnapshotRequest(0), default);
            Assert.That(region.Events.Count(x => x.Kind == "badge_awarded"), Is.EqualTo(1));
            Assert.That((await _backend.GetRegionSnapshotAsync(new GetRegionSnapshotRequest(region.Events.Last().Id), default)).Events, Is.Empty);
            var wallet = await _backend.GetWalletAsync(new GetWalletRequest(100), default);
            Assert.That(wallet.Entries.Sum(x => x.Delta), Is.EqualTo(wallet.Balance));
        }

        [Test]
        public async Task RejectsInvalidBatchAndEveryTamperedFieldWithoutAdvancing()
        {
            var start = await Start(_mission);
            string id = start.AttemptId;
            await AnswerGroup(id);
            var deploy = new StartWaveRequest(id, 1, Plan(1), Key());
            Error("OCCUPIED_SLOT", () => _backend.StartWaveAsync(deploy with
            {
                Commands = Plan(1).Append(
                new DeploymentCommand(5, "placeTower", 1, "bolt_tower")).ToArray()
            }, default));
            Assert.That((await State(id)).ExpectedSeq, Is.EqualTo(1));
            await _backend.StartWaveAsync(deploy, default);
            var report = Simulate(start, await State(id));
            foreach (var invalid in new[] { report with { SimHash = "fake" }, report with { Ticks = report.Ticks + 1 },
                report with { TownHallHpAfter = report.TownHallHpAfter - 1 },
                report with { LowestStructureHp = new Dictionary<string,int>() },
                report with { EnemyKillsByType = new Dictionary<string,int>() },
                report with { RobotsAliveBySquad = new Dictionary<int,int>() } })
                Error("IMPLAUSIBLE_RESULT", () => _backend.ReportWaveAsync(invalid, default));
            Assert.That((await State(id)).Phase, Is.EqualTo("wave_running"));
            await _backend.ReportWaveAsync(report, default);
            Error("IDEMPOTENCY_MISMATCH", () => _backend.ReportWaveAsync(report with { SimHash = "fake" }, default));
        }

        [Test]
        public async Task RetryAndContestExpiryKeepOnlyConfirmedResults()
        {
            Error("CONTEST_NOT_OPEN", () => Start(_contest));
            _backend.OpenContest();
            var start = await Start(_contest);
            var q = start.State.PendingQuestion!;
            var wrong = await _backend.SubmitAnswerAsync(new SubmitAnswerRequest(start.AttemptId, q.QuestionVersionId,
                new Answer(Text: "0"), Key()), default);
            Assert.That(wrong.CorrectAnswerDisplay, Is.EqualTo("6"));
            await AnswerGroup(start.AttemptId);
            _clock.UtcNowUnixMs += 86400000;
            var state = await State(start.AttemptId);
            Assert.That(state.State, Is.EqualTo("locked"));
            Assert.That(state.Results.First().Outcome, Is.EqualTo("after_retry"));
            Error("CONTEST_CLOSED", () => _backend.StartWaveAsync(new StartWaveRequest(start.AttemptId, 1, Plan(1), Key()), default));
            var board = await _backend.GetContestBoardAsync(new GetContestBoardRequest(_contest.Contest!.ContestId), default);
            var mine = board.Rows.Single(x => x.StudentId == _student);
            Assert.That(mine.Score, Is.EqualTo(36));
            Assert.That(mine.Rank, Is.EqualTo(2));
            Assert.That(mine.Badge, Is.EqualTo("silver"));
        }
    }
}
