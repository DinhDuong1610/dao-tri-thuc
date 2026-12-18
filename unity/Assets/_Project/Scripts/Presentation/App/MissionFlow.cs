using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DaoTriThuc.Application.Ports;
using DaoTriThuc.Presentation.Combat;
using UnityEngine;
using UnityEngine.UIElements;

namespace DaoTriThuc.Presentation.App
{
    public sealed partial class GameApp
    {
        StartAttemptResponse start;
        AttemptState state;
        CombatRunner runner;
        CombatView view;
        bool paused;
        string finishKey;
        bool finishing;

        string checkpointKey;
        int checkpointWave;
        public AttemptState State => state;
        public FinishAttemptResponse Result { get; private set; }
        public bool Feedback { get; private set; }
        public long Tick => runner?.State.TickCount ?? 0;
        public bool FastForward { get; set; }

        async Task FinishMission()
        {
            finishing = true;
            pendingLabel.text = "Đang ghi kết quả…";
            Result = await api.FinishAttemptAsync(new(start.AttemptId, finishKey), Token);
            finishing = false;
            pilot?.Finished(start.AttemptId, mission.AssignmentId, start.Mode == "mission" &&
                Result.Learning.Passed && (!mission.LearningRewardClaimed ||
                    Result.Rewards.Any(reward => reward.Kind == "learning_first")));
            Results();
        }

        public void BeginMission()
        {
            var request = new StartAttemptRequest(mission.AssignmentId, mission.PracticeAvailable && mission.Contest == null, Key());
            Run(async () =>
            {
                start = await api.StartAttemptAsync(request, Token);
                pilot?.Started(start.AttemptId, mission.AssignmentId, start.Mode, start.Resumed);
                finishing = false;
                finishKey = Key();
                checkpointWave = 0;
                Result = null;
                await Resume();
            });
        }

        public void Recover() => Run(Resume);
        async Task Resume()
        {
            StartPilot();
            state = await api.GetAttemptStateAsync(new(start.AttemptId), Token);
            if (state.State != "active")
            {
                if (start.Mode == "contest" && state.State == "locked") LockedContestResult();
                else if (start.Mode == "contest") await LoadContest(mission.Contest.ContestId);
                else await Island();
                return;
            }
            if (state.Phase == "result")
            {
                await FinishMission();
                return;
            }
            int balance = (await api.GetWalletAsync(new(1), Token)).Balance;
            Page("SCR-PVE");
            Feedback = false;
            bool question = state.PendingQuestion != null;
            bool deploy = state.Phase == "deploying";
            if (question || deploy) DrawIsland(null, false);
            Show(page, "panel-question", question);
            Show(page, "panel-deploy", deploy);
            Show(page, "panel-squad-hud", false);
            Need<Label>(page, "lbl-paused").parent.style.display = question ? DisplayStyle.Flex : DisplayStyle.None;
            Set(page, "lbl-wave-progress", $"Đợt {state.CurrentWave} / {start.WaveCount}");
            var bar = Need<ProgressBar>(page, "bar-wave-progress");
            bar.highValue = start.WaveCount;
            bar.value = state.CurrentWave;
            Set(page, "lbl-material", balance.ToString());
            Set(page, "lbl-reinforce", state.Reinforcement.ToString());
            Health(state.BaseHp);
            Bind(page, "btn-pause", () => Pause(true));
            Bind(page, "btn-resume", () => Pause(false));
            Bind(page, "btn-pause-settings", Settings);
            Bind(page, "btn-quit-mission", () => Confirm("Rời nhiệm vụ? Em có thể tiếp tục lượt đã lưu.", GoHome));
            if (question) QuestionPanel(state.PendingQuestion);
            else if (deploy) Deployment();
            else
            {
                runner = new CombatRunner(BattleReplay.Restore(start, state, config, rules));
                var rows = Empty(page, "list-squad-status");
                Show(page, "panel-squad-hud", runner.State.Squads.Count != 0);
                foreach (var squad in runner.State.Squads)
                {
                    var row = Component(rows, "SquadStatusRow");
                    Set(row, "lbl-squad-name", $"{Unit(squad.Type.Id)} #{squad.SquadId}");
                    Set(row, "lbl-squad-rally", "Điểm " + (char)('A' + squad.RallyPoint.Id - 1));
                    void Alive() => Set(row, "lbl-squad-alive", $"{squad.Robots.Count(r => r.Hp > 0)}/{squad.Robots.Count} robot");
                    Alive();
                    row.schedule.Execute(Alive).Every(200);
                }
                if (Stage)
                {
                    FocusGrid();
                    view = new CombatView(Stage, runner, start.Buildings);
                    ApplyAudio();
                }
            }
        }

        string HallHealth(int hp) =>
            $"Nhà chính {hp * start.BaseHpDisplayMultiplier} / {config.BaseHp * start.BaseHpDisplayMultiplier}";

        void Health(int hp)
        {
            Set(page, "lbl-base-hp", HallHealth(hp));
            var bar = Need<ProgressBar>(page, "bar-base-hp");
            bar.highValue = config.BaseHp;
            bar.value = hp;
        }

        public void Pause(bool value)
        {
            paused = value;
            Show(page, "panel-pause-menu", value);
            Show(page, "panel-question", !value && state.PendingQuestion != null);
            Show(page, "panel-deploy", !value && state.Phase == "deploying");
        }

        void QuestionPanel(PendingQuestion q)
        {
            Set(page, "lbl-question-meta", q.Role == "variant" ? "Thử lại" : state.Phase == "review" ? "Ôn tập" : "Python");
            Set(page, "lbl-requirement-progress", $"Đạt {state.Learning.Met}/{start.RequirementCount}");
            Set(page, "lbl-question-text", q.Prompt);
            var code = Empty(page, "slot-code");
            Show(page, "slot-code", !string.IsNullOrEmpty(q.CodeBlock));
            var snippet = new Label(q.CodeBlock) { enableRichText = false };
            snippet.AddToClassList("c-code__text");
            snippet.style.color = Color.white;
            snippet.style.fontSize = 18;
            snippet.style.whiteSpace = WhiteSpace.Normal;
            code.Add(snippet);
            Show(page, "panel-feedback", false);
            Show(page, "btn-continue", false);
            Show(page, "btn-submit-answer", true);
            Show(page, "txt-short-answer", q.Kind == "shortAnswer");
            Answer choice = null;
            var submit = Bind(page, "btn-submit-answer", () => Submit(choice));
            submit.SetEnabled(false);
            Button selected = null;
            for (int i = 0; i < 4; i++)
            {
                string id = "btn-answer-" + "abcd"[i];
                bool binary = q.Kind == "trueFalse";
                bool visible = binary ? i < 2 : i < (q.Options?.Count ?? 0);
                Show(page, id, visible);
                if (!visible) continue;
                var button = Need<Button>(page, id);
                button.RemoveFromClassList("is-correct");
                Need<VisualElement>(button, "img-answer-state").RemoveFromClassList("ic-check");
                Set(button, "lbl-answer-text", binary ? i == 0 ? "Đúng" : "Sai" : q.Options[i].Text);
                var answer = binary ? new Answer(Value: i == 0) : new Answer(OptionId: q.Options[i].Id);
                button.RemoveFromClassList("is-selected");
                button.clicked += () =>
                {
                    selected?.RemoveFromClassList("is-selected");
                    selected = button;
                    button.AddToClassList("is-selected");
                    choice = answer;
                    submit.SetEnabled(true);
                };
            }
            Need<TextField>(page, "txt-short-answer").RegisterValueChangedCallback(e =>
            {
                choice = new Answer(Text: e.newValue);
                submit.SetEnabled(!string.IsNullOrWhiteSpace(e.newValue));
            });
            Bind(page, "btn-continue", Recover);
        }

        public void Submit(Answer answer)
        {
            var req = new SubmitAnswerRequest(start.AttemptId, state.PendingQuestion.QuestionVersionId, answer, Key());
            Run(async () =>
            {
                var response = await api.SubmitAnswerAsync(req, Token);
                Feedback = true;
                foreach (char letter in "abcd") Need<Button>(page, "btn-answer-" + letter).SetEnabled(false);
                Need<TextField>(page, "txt-short-answer").SetEnabled(false);
                Show(page, "btn-submit-answer", false);
                Show(page, "btn-continue", true);
                Show(page, "panel-feedback", true);
                var feedback = Need<VisualElement>(page, "panel-feedback");
                Cue(response.Correct ? "SFX-UI-CONFIRM" : "SFX-UI-ERROR");
                feedback.EnableInClassList("c-feedback--correct", response.Correct);
                feedback.EnableInClassList("c-feedback--wrong", !response.Correct);
                var icon = Need<VisualElement>(feedback, "img-feedback-icon");
                icon.EnableInClassList("ic-check", response.Correct);
                icon.EnableInClassList("ic-cross", !response.Correct);
                page.Q<Label>(className: "scr-pve__btn-continue-label").text =
                    response.Phase == "deploying" ? "TIẾP TỤC BỐ TRÍ" : "TIẾP TỤC";
                Set(page, "lbl-requirement-progress", $"Đạt {response.Learning.Met}/{start.RequirementCount}");
                Set(page, "lbl-feedback-title", response.Correct ? $"Chính xác! +{response.ReinforcementGranted} tiếp viện" : "Chưa đúng");
                Set(page, "lbl-feedback-body", response.Explanation + (response.Correct ? "" : " " + response.CorrectAnswerDisplay));
                Set(page, "lbl-reinforce", response.Reinforcement.ToString());
                if (response.Rewards.Count > 0) Set(page, "lbl-material", response.Rewards.Last().BalanceAfter.ToString());
            });
        }

        Action refreshDeployment;
        readonly List<DeploymentCommand> draft = new();
        static string Unit(string id) => id.Split('_')[0] switch
        {
            "bolt" => "Nỏ",
            "frost" => "Băng",
            "guard" => "Cận chiến",
            "archer" => "Cung",
            _ => "Pháo"
        };

        void Card(VisualElement list, string type, int cost, int count, Action select)
        {
            bool squad = count > 0;
            var card = Component(list, squad ? "SquadCard" : "UnitCard");
            card.AddToClassList("scr-pve__card-slot");
            Set(card, squad ? "lbl-squad-name" : "lbl-unit-name", Unit(type));
            Set(card, squad ? "lbl-squad-cost" : "lbl-unit-cost", cost + " tiếp viện");
            if (squad) Set(card, "lbl-squad-count", count + " robot");
            var portrait = Need<VisualElement>(card, "img-portrait");
            portrait.RemoveFromClassList(squad ? "pt-robot-guard-lv1" : "pt-tower-bolt-lv1");
            string family = squad ? "robot" : "tower";
            portrait.AddToClassList($"pt-{family}-{type.Split('_')[0]}-lv1");
            card.RegisterCallback<ClickEvent>(_ => select());
        }
        void Deployment()
        {
            draft.Clear();
            int slot = 1;
            bool first = start.Mode != "contest" && !Seen("deploy") && state.CurrentWave == 1;
            bool squadTab = false;
            var confirmed = state.Waves.SelectMany(w => w.Commands).ToArray();
            int last = confirmed.Where(c => c.Kind == "buySquad").Select(c => c.SquadId.Value).DefaultIfEmpty().Max();
            int squad = last;
            int Next() => state.ExpectedSeq + draft.Count;
            int NewId() => last + draft.Count(c => c.Kind == "buySquad") + 1;
            var towers = Empty(page, "list-tower-cards");
            var squads = Empty(page, "list-squad-cards");
            var owned = Empty(page, "list-owned-squads");
            Set(page, "lbl-deploy-reinforce", state.Reinforcement + " tiếp viện");
            void Refresh()
            {
                int pending = NewId() - last - 1;
                Set(page, "lbl-squad-cap", pending == 0 ? last + " đội đã mua" : $"{last} đội · chờ {pending}");
                Set(page, "lbl-rally-target", squad == 0 ? "Chọn tiểu đội" : "Đội " + squad);
                string Summary(DeploymentCommand c) => c.Kind switch
                {
                    "placeTower" => $"{Unit(c.TowerType)} {c.SlotId}",
                    "upgradeTower" => $"Nâng {c.SlotId}",
                    "buySquad" => $"{Unit(c.SquadType)} #{c.SquadId}",
                    _ => $"#{c.SquadId} → {(char)('A' + c.RallyPointId.Value - 1)}"
                };
                var hint = Need<Label>(page, "lbl-deploy-hint");
                hint.tooltip = string.Join(" · ", draft.Select(Summary));
                hint.text = draft.Count == 0 ? $"Đang chọn bệ {slot} · Chọn tháp hoặc tiểu đội" :
                    $"Bệ {slot} · Chờ xác nhận ({draft.Count}) · " + string.Join(", ", draft.Skip(Math.Max(0, draft.Count - 3)).Select(Summary));
                if (first)
                {
                    bool rally = squadTab && squad > 0 && !draft.Any(c => c.Kind == "setRally" && c.SquadId == squad);
                    string key = rally ? "rally" : squadTab && squad == 0 ? "squad" :
                        draft.Count == 0 ? "tower" : "ready";
                    hint.text = vi["tutorial.deploy." + key].Replace("{slot}", slot.ToString());
                    hint.style.color = new Color(.49f, .9f, 1);
                    foreach (string id in new[] { "list-tower-cards", "list-squad-cards", "panel-rally-bar", "btn-start-wave" })
                    {
                        var item = Need<VisualElement>(page, id);
                        bool highlight = id == (key switch
                        {
                            "tower" => "list-tower-cards", "squad" => "list-squad-cards",
                            "rally" => "panel-rally-bar", _ => "btn-start-wave"
                        });
                        item.style.borderBottomWidth = highlight ? 3 : 0;
                        item.style.borderBottomColor = new Color(.49f, .9f, 1);
                    }
                }
                owned.Clear();
                for (int i = 1; i < NewId(); i++)
                {
                    int id = i;
                    Choice(owned, (id > last ? "Chờ · " : "") + "Đội " + id, () => { squad = id; Refresh(); });
                }
            }
            void Add(DeploymentCommand command, string title)
            {
                draft.Add(command);
                Refresh();
                Toast("Chờ xác nhận · " + title);
            }
            void Tab(bool robots)
            {
                Need<Button>(page, "tab-deploy-squads").EnableInClassList("is-selected", robots);
                Need<Button>(page, "tab-deploy-towers").EnableInClassList("is-selected", !robots);
                Show(page, "list-squad-cards", robots);
                Show(page, "list-tower-cards", !robots);
                Show(page, "panel-tower-slots", !robots);
                Show(page, "panel-rally-bar", robots);
                squadTab = robots;
                Refresh();
            }
            Bind(page, "tab-deploy-towers", () => Tab(false));
            Bind(page, "tab-deploy-squads", () => Tab(true)).text = $"Tiểu đội ({config.Squads.Types.Count})";
            for (int i = 1; i <= 5; i++)
            {
                int id = i;
                var b = Bind(page, "slot-" + (id - 1), () => { slot = id; Refresh(); });
                if (confirmed.Any(c => c.SlotId == id))
                {
                    b.text = $"Bệ {id} •";
                    b.tooltip = "Đã đặt tháp";
                }
            }
            foreach (var t in config.Towers)
                Card(towers, t.Id, t.Cost, 0, () =>
                    Add(new(Next(), "placeTower", slot, t.Id), Unit(t.Id) + " ở bệ " + slot));
            void DeployAction(VisualElement list, string text, Action click)
            {
                var button = Choice(list, text, click);
                button.AddToClassList("scr-pve__deploy-action");
                button.style.whiteSpace = WhiteSpace.NoWrap;
            }
            DeployAction(towers, "Nâng · " + config.Upgrade.Cost, () => Add(new(Next(), "upgradeTower", slot), "Nâng bệ " + slot));
            foreach (var t in config.Squads.Types)
                Card(squads, t.Id, t.Cost, t.RobotCount, () =>
                {
                    squad = NewId();
                    Add(new(Next(), "buySquad", SquadId: squad, SquadType: t.Id), Unit(t.Id) + " · Đội " + squad);
                });
            foreach (var list in new[] { squads, towers })
                DeployAction(list, "Xóa lệnh chờ", () => { draft.Clear(); squad = last; Refresh(); Show(page, "panel-deploy-error", false); });
            for (int i = 0; i < 3; i++)
            {
                int id = i + 1;
                Bind(page, "btn-rally-" + "abc"[i], () =>
                {
                    if (squad > 0) Add(new(Next(), "setRally", SquadId: squad, RallyPointId: id), $"Đội {squad} → {id}");
                });
            }
            Bind(page, "btn-start-wave", Launch);
            refreshDeployment = Refresh;
            Tab(false);
        }

        public void Launch()
        {
            var request = new StartWaveRequest(start.AttemptId, state.CurrentWave, draft.ToArray(), Key());
            Show(page, "overlay-deploy-pending", true);
            Run(async () =>
            {
                var accepted = await api.StartWaveAsync(request, Token);
                if (!accepted.Accepted) { Show(page, "overlay-deploy-pending", false); return; }
                if (start.Mode != "contest" && state.CurrentWave == 1 && !Seen("deploy")) Remember("deploy");
                await Resume();
            });
        }

        void Update()
        {
            UpdateMusic();
            if (Busy || overlay != null || paused) { view?.Render(); return; }
            if (ScreenId == "SCR-REGION" && Time.unscaledTime >= nextPoll) { _ = Execute(Region, polling: true); return; }
            if (runner == null) return;
            runner.Advance(FastForward ? 5 : Time.deltaTime, s => view?.AfterTick(s));
            view?.Render();
            if (!runner.State.IsFinished)
            {
                Health(runner.State.TownHallHp);
                return;
            }
            if (checkpointWave != state.CurrentWave)
            {
                checkpointWave = state.CurrentWave;
                checkpointKey = Key();
            }
            var r = runner.State.GetResult();
            var req = new ReportWaveRequest(start.AttemptId, state.CurrentWave, r.TownHallHpAfter, r.EnemyKillsByType,
                r.RobotsAliveBySquad, r.LowestStructureHp, runner.State.TickCount, r.SimHash, checkpointKey);
            Run(async () =>
            {
                var checkpoint = await api.ReportWaveAsync(req, Token);
                if (!checkpoint.Accepted) throw new BackendException("IMPLAUSIBLE_RESULT", 409, null);
                Cue(r.TownHallHpAfter > 0 ? "SFX-WIN" : "SFX-LOSE");
                await Resume();
            });
        }
    }
}
