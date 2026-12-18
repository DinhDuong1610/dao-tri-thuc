#if !UNITY_5_3_OR_NEWER || UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DaoTriThuc.Application.Ports;
using DaoTriThuc.Domain.Combat.Core;
using DaoTriThuc.Domain.Combat.Reinforcement;
using DaoTriThuc.Domain.Economy;
using DaoTriThuc.Domain.Island;
using DaoTriThuc.Domain.Learning;

namespace DaoTriThuc.Infrastructure.Mock
{
    public sealed partial class FullMockBackend
    {
        public Task<StartWaveResponse> StartWaveAsync(StartWaveRequest request, CancellationToken ct) => Call(() =>
        {
            if (request.Commands == null) throw Error(BackendErrorCodes.ValidationFailed);
            var snapshot = request with { Commands = Array.AsReadOnly(request.Commands.ToArray()) };
            return Write(request.IdempotencyKey, snapshot, () => Deploy(snapshot),
                old => old is StartWaveRequest wave && (wave with { Commands = snapshot.Commands }) == snapshot &&
                    wave.Commands.SequenceEqual(snapshot.Commands));
        }, ct);

        private StartWaveResponse Deploy(StartWaveRequest request)
        {
            var a = Require(request.AttemptId, AttemptPhases.Deploying);
            if (request.Wave != a.Funds.Wave) throw Error(BackendErrorCodes.WrongPhase);
            int seq = a.Seq;
            var commands = new List<DeployCommand>();
            foreach (var c in request.Commands)
            {
                if (c == null) throw Error(BackendErrorCodes.ValidationFailed);
                if (c.Seq != seq) throw Error(BackendErrorCodes.SeqGap, "{\"expectedSeq\":" + seq + "}");
                commands.Add(BattleReplay.ToCommand(c, request.Wave, a.Battle.Layout));
                seq++;
            }

            int reinforcement = a.Sim == null ? a.Funds.Balance : a.Funds.GrantedThisWave;
            try
            {
                a.Sim = a.Sim == null
                    ? a.Funds.DeployFirst(_combat, a.Battle.Layout, a.Seed, commands, a.Battle.Options)
                    : a.Funds.DeployNext(a.Sim, commands);
            }
            catch (CombatDeploymentException ex)
            {
                throw Error(ex.Code.ToUpperInvariant());
            }

            var confirmed = new ConfirmedWave(request.Wave, reinforcement, request.Commands);
            a.Waves.Add(confirmed);
            a.Seq = seq;
            a.LastWrite = _clock.UtcNowUnixMs;
            a.Phase = AttemptPhases.WaveRunning;
            return new StartWaveResponse(true, a.Funds.Balance, confirmed, a.Phase);
        }

        public Task<ReportWaveResponse> ReportWaveAsync(ReportWaveRequest request, CancellationToken ct) =>
            Call(() => WriteReport(request, Checkpoint), ct);

        private ReportWaveResponse Checkpoint(ReportWaveRequest request)
        {
            var a = Require(request.AttemptId, AttemptPhases.WaveRunning);
            if (request.Wave != a.Funds.Wave) throw Error(BackendErrorCodes.WrongPhase);
            // This private simulation never consumes client state. Cache its end even on a rejected report.
            var sim = a.Sim!;
            while (!sim.IsFinished) sim.Tick();
            var r = sim.GetResult();
            string? rule = request.TownHallHpAfter != r.TownHallHpAfter ? "townHallHpAfter" :
                request.Ticks != sim.TickCount ? "ticks" :
                !Same(request.EnemyKillsByType, r.EnemyKillsByType) ? "enemyKillsByType" :
                !Same(request.RobotsAliveBySquad, r.RobotsAliveBySquad) ? "robotsAliveBySquad" :
                !Same(request.LowestStructureHp, r.LowestStructureHp) ? "lowestStructureHp" :
                request.SimHash != r.SimHash ? "simHash" : null;
            if (rule != null) throw Error(BackendErrorCodes.ImplausibleResult, "{\"rule\":\"" + rule + "\"}");

            if (a.Mode == RewardMode.Contest) _contest.ConfirmWave(a.Id, request.Wave, r.TownHallHpAfter);
            a.Hp = r.TownHallHpAfter;
            a.LastWrite = _clock.UtcNowUnixMs;
            if (r.Lost || request.Wave == _set.WaveCount)
            {
                a.Outcome = r.Lost ? CombatOutcomes.Lost : CombatOutcomes.Won;
                a.Funds.Enter(ReinforcementPhase.Review);
                a.Phase = a.Learning.Complete ? AttemptPhases.Result : AttemptPhases.Review;
                if (!a.Learning.Complete) a.Learning.Advance(LearningStep.Review);
            }
            else
            {
                a.Funds.Enter(ReinforcementPhase.Questions);
                a.Phase = AttemptPhases.Questions;
                a.Learning.Advance(LearningStep.NextGroup);
            }

            bool flagged = a.Outcome == CombatOutcomes.Won && a.Waves.All(x => x.Commands.Count == 0) ||
                r.Lost && sim.Structures.Where(x => x.Placement.Type is not ("wall" or "gate")).All(x => x.LowestHp == x.MaxHp);
            return new ReportWaveResponse(true, a.Phase, a.Funds.Wave, a.Hp, a.Outcome, Grant(a), flagged);
        }

        public Task<FinishAttemptResponse> FinishAttemptAsync(FinishAttemptRequest request, CancellationToken ct) =>
            Call(() => Write(request.IdempotencyKey, request, () =>
            {
                var a = Require(request.AttemptId, AttemptPhases.Result, AttemptPhases.Review);
                var results = _set.Requirements.Select(r => new FinishedRequirement(_ids[r.Code], r.Title,
                    Outcome(a.Learning.OutcomeOf(r.Code)))).ToArray();
                var learning = new FinishedLearning(a.Learning.MetCount, _set.PassThreshold, a.Learning.Passed,
                    Array.AsReadOnly(results));
                var row = a.Mode == RewardMode.Contest ? Board().Single(x => x.StudentId == Student) : null;
                var repair = Damage(a);
                a.End(AttemptStatuses.Completed);
                return new FinishAttemptResponse(learning, new FinishedCombat(a.Outcome, a.Hp), a.Rewards.AsReadOnly(),
                    _balance, row == null ? null : new FinishedContest(row.Score, row.Rank), repair);
            }), ct);

        private IReadOnlyList<RepairQuote> Damage(Attempt a)
        {
            if (a.Mode == RewardMode.Contest) return Array.Empty<RepairQuote>();
            var hp = a.Sim!.GetResult().LowestStructureHp.ToDictionary(x => x.Key, x => x.Value);
            hp.Add(a.Island.Buildings.Single(x => x.Type == "town_hall").Id, a.Hp);
            var damaged = _rules.PreviewDamage(a.Island, hp).Buildings
                .Where(x => !x.Stored && x.Status != StructureRepairStatus.Intact).ToDictionary(x => x.Id);
            // Merge damage by identity without rolling back edits made after the snapshot.
            var merged = _island.Buildings.Select(b => damaged.TryGetValue(b.Id, out var d) && d.Status >= b.Status
                ? b with { Status = d.Status, RepairCost = d.RepairCost } : b).ToArray();
            if (!merged.SequenceEqual(_island.Buildings)) _island = new IslandState(_island.Version + 1, merged);
            return Array.AsReadOnly(damaged.Values.OrderBy(x => x.Id, StringComparer.Ordinal)
                .Select(x => new RepairQuote(x.Id, x.Status.ToString().ToLowerInvariant(), x.RepairCost)).ToArray());
        }
    }
}
#endif
