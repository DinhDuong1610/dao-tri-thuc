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
                lastAssignment = mission.AssignmentId;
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
            lastMet = state.Learning.Met;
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
            Page("SCR-PVE");
            Feedback = false;
            bool question = state.PendingQuestion != null;
            bool deploy = state.Phase == "deploying";
            if (question || deploy) DrawIsland(null, false);
            Show(page, "panel-question", question);
            Show(page, "panel-deploy", deploy);
            Show(page, "panel-squad-hud", false);
            Need<Label>(page, "lbl-paused").parent.style.display = question ? DisplayStyle.Flex : DisplayStyle.None;
            timeline = new BattleTimeline(config.Waves.Single(w => w.Index == state.CurrentWave), config.TickMs);
            displayedKills = -1;
            displayedHp = state.BaseHp;
            Set(page, "lbl-battle-island", Short(home?.Name ?? vi["battle.island"], 18));
            Need<Label>(page, "lbl-material").parent.style.display = DisplayStyle.None;
            Progress();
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
                Banner(string.Format(vi["battle.start"], state.CurrentWave));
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
                    // The grid ends at the walls. Include both beaches and the boats' approach.
                    var extent = new Vector3(rules.Grid.WidthMm, 0, rules.Grid.HeightMm) * .001f;
                    var bounds = new Bounds(extent / 2, extent + new Vector3(4, 0, 4));
                    foreach (var dock in Stage.Landings)
                        bounds.Encapsulate(dock.transform.position - dock.transform.forward * 5);
                    ConfigureCamera(bounds, 0);
                    view = CreateBattleView(start.Buildings);
                    ApplyAudio();
                }
            }
        }

        // CombatView owns a scene root per wave. A disposed wave can still exist until end of frame.
        IEnumerable<Transform> BattleHalls() => Stage.gameObject.scene.GetRootGameObjects()
            .Where(root => root.name == "Wave")
            .SelectMany(root => root.transform.Cast<Transform>())
            .Where(child => child.name.StartsWith("PF_Bld_TownHall_L", StringComparison.Ordinal));

        CombatView CreateBattleView(IReadOnlyList<IslandBuilding> buildings)
        {
            var battle = new CombatView(Stage, runner, buildings);
            // Keep the cheapest mesh at full-island zoom, even on Low. Only change live instances.
            foreach (var hall in BattleHalls())
            foreach (var group in hall.GetComponentsInChildren<LODGroup>())
            {
                var levels = group.GetLODs();
                if (levels.Length == 0 || levels[^1].screenRelativeTransitionHeight == 0) continue;
                levels[^1].screenRelativeTransitionHeight = 0;
                group.SetLODs(levels);
            }
            return battle;
        }

        string HallHealth(int hp) =>
            $"Nhà chính {hp * start.BaseHpDisplayMultiplier} / {config.BaseHp * start.BaseHpDisplayMultiplier}";

        BattleTimeline timeline;
        int displayedKills, displayedHp;
        float hitAt;
        Label damageText;

        void Progress()
        {
            int kills = runner == null ? 0 : timeline.Defeated(Tick, runner.State.Enemies.Count);
            if (kills == displayedKills) return;
            displayedKills = kills;
            Set(page, "lbl-wave-progress", string.Format(vi["battle.progress"],
                state.CurrentWave, start.WaveCount, kills, timeline.Total));
            var bar = Need<ProgressBar>(page, "bar-wave-progress");
            bar.highValue = timeline.Total;
            bar.value = kills;
        }

        void Banner(string text)
        {
            var title = Need<Label>(page, "lbl-wave-banner");
            title.text = text;
            title.parent.EnableInClassList("c-wave-banner--won", text == vi["battle.complete"]);
            title.parent.style.display = DisplayStyle.Flex;
            title.schedule.Execute(() => title.parent.style.display = DisplayStyle.None).StartingIn(1600);
        }

        void Health(int hp)
        {
            Progress();
            if (hp < displayedHp)
            {
                hitAt = Time.unscaledTime;
                if (damageText == null || damageText.panel == null)
                {
                    damageText = new Label { pickingMode = PickingMode.Ignore };
                    damageText.AddToClassList("battle-damage");
                    page[0].Add(damageText);
                }
                damageText.text = "−" + ((displayedHp - hp) * start.BaseHpDisplayMultiplier);
                damageText.style.display = DisplayStyle.Flex;
                Need<Label>(page, "lbl-base-hp").AddToClassList("battle-hit");
            }
            displayedHp = hp;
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
            page[0].AddToClassList("is-answering");
            Set(page, "lbl-question-meta", q.Role == "variant" ? "Lần 2" : state.Phase == "review" ? "Ôn tập" : "Python");
            Set(page, "lbl-requirement-progress", $"Đạt {state.Learning.Met}/{start.RequirementCount}");
            Set(page, "lbl-question-text", q.Prompt);
            var code = Empty(page, "slot-code");
            Show(page, "slot-code", !string.IsNullOrEmpty(q.CodeBlock));
            var snippet = new Label(LearningDisplay.Python(q.CodeBlock)) { enableRichText = true };
            snippet.AddToClassList("c-code__text");
            code.Add(snippet);
            Show(page, "panel-feedback", false);
            Show(page, "btn-continue", false);
            Show(page, "btn-submit-answer", true);
            Show(page, "txt-short-answer", q.Kind == "shortAnswer");
            Answer choice = null;
            var submit = Bind(page, "btn-submit-answer", () => Submit(choice));
            var field = Need<TextField>(page, "txt-short-answer");
            bool typing = q.Kind == "shortAnswer";
            Set(page, "lbl-question-grant", state.Phase == "review" ? "Ôn tập · Không cộng tiếp viện" :
                $"Đúng: +{config.Reinforcement.PerRequirementMet}");
            void Ready(bool ready)
            {
                submit.SetEnabled(ready);
                Set(page, "lbl-answer-hint", ready ? typing ? "Enter để nộp" : "" :
                    typing ? "Gõ câu trả lời" : "Chọn một đáp án");
            }
            Ready(false);
            if (typing)
            {
                field.textEdition.placeholder = "Gõ kết quả, ví dụ 6";
                field.textEdition.hidePlaceholderOnFocus = false;
                field.schedule.Execute(() => { if (!Feedback && !paused && overlay == null) field.Focus(); });
                field.RegisterValueChangedCallback(e =>
                {
                    choice = new Answer(Text: e.newValue);
                    Ready(!string.IsNullOrWhiteSpace(e.newValue));
                });
                field.RegisterCallback<KeyDownEvent>(e =>
                {
                    if (e.keyCode != KeyCode.Return && e.keyCode != KeyCode.KeypadEnter) return;
                    e.StopPropagation();
                    if (!Busy && !Feedback && !paused && overlay == null && submit.enabledInHierarchy) Submit(choice);
                }, TrickleDown.TrickleDown);
            }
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
                    Ready(true);
                    Cue("SFX-UI-CLICK");
                };
            }
            Bind(page, "btn-continue", Recover);
        }

        public void Submit(Answer answer)
        {
            var req = new SubmitAnswerRequest(start.AttemptId, state.PendingQuestion.QuestionVersionId, answer, Key());
            Run(async () =>
            {
                var response = await api.SubmitAnswerAsync(req, Token);
                lastMet = response.Learning.Met;
                Feedback = true;
                foreach (char letter in "abcd")
                {
                    var button = Need<Button>(page, "btn-answer-" + letter);
                    if (button.ClassListContains("is-selected"))
                    {
                        button.RemoveFromClassList("is-selected");
                        button.AddToClassList(response.Correct ? "is-correct" : "is-wrong");
                        Need<VisualElement>(button, "img-answer-state").AddToClassList(response.Correct ? "ic-check" : "ic-cross");
                    }
                    button.SetEnabled(false);
                }
                Need<TextField>(page, "txt-short-answer").SetEnabled(false);
                Show(page, "btn-submit-answer", false);
                Show(page, "question-tip", false);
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
                bool retrying = response.NextQuestion?.Role == "variant";
                string title = response.Correct
                    ? state.PendingQuestion.Role == "variant" ? "Đúng ở lần 2!" : "Chính xác!"
                    : retrying ? "Chưa đúng · Thử lần 2 nhé!" : "Chưa đúng · Sẽ ôn lại sau";
                if (response.ReinforcementGranted > 0)
                {
                    title += $" +{response.ReinforcementGranted} tiếp viện";
                    FlyResource(page[0], icon, Need<Label>(page, "lbl-reinforce"), "ic-reinforce");
                }
                Set(page, "lbl-feedback-title", title);
                string body = response.Explanation ?? "";
                if (!response.Correct && !string.IsNullOrEmpty(response.CorrectAnswerDisplay))
                    body = $"Đáp án: {response.CorrectAnswerDisplay}. " + body;
                Set(page, "lbl-feedback-body", body.Trim());
                feedback.schedule.Execute(() => feedback.GetFirstAncestorOfType<ScrollView>().ScrollTo(feedback));
                Set(page, "lbl-reinforce", response.Reinforcement.ToString());
                if (response.Rewards.Count > 0) Set(page, "lbl-material", response.Rewards.Last().BalanceAfter.ToString());
            });
        }

        Action refreshDeployment;
        readonly List<DeploymentCommand> draft = new();
        string Unit(string id) => id.Split('_')[0] switch
        {
            "bolt" => vi["unit.bolt"],
            "frost" => "Băng",
            "guard" => vi["unit.guard"],
            "archer" => vi["unit.archer"],
            _ => "Pháo"
        };

        VisualElement Card(VisualElement list, string type, int cost, int count, Action select)
        {
            bool squad = count > 0;
            var card = Component(list, squad ? "SquadCard" : "UnitCard");
            card.name = type;
            card.AddToClassList("scr-pve__card-slot");
            Set(card, squad ? "lbl-squad-name" : "lbl-unit-name", Unit(type));
            Set(card, squad ? "lbl-squad-cost" : "lbl-unit-cost", cost + " tiếp viện");
            if (squad) Set(card, "lbl-squad-count", count + " robot");
            var portrait = Need<VisualElement>(card, "img-portrait");
            portrait.RemoveFromClassList(squad ? "pt-robot-guard-lv1" : "pt-tower-bolt-lv1");
            string family = squad ? "robot" : "tower";
            portrait.AddToClassList($"pt-{family}-{type.Split('_')[0]}-lv1");
            card.RegisterCallback<ClickEvent>(_ => { if (card.enabledInHierarchy) { Cue("SFX-UI-CLICK"); select(); } });
            return card;
        }
        Action positionPads;

        void Deployment()
        {
            draft.Clear();
            string selected = null;
            bool first = start.Mode != "contest" && !Seen("deploy") && state.CurrentWave == 1;
            bool squadTab = false;
            var confirmed = state.Waves.SelectMany(w => w.Commands).ToArray();
            int last = confirmed.Where(c => c.Kind == "buySquad").Select(c => c.SquadId.Value).DefaultIfEmpty().Max();
            int squad = 0;
            int Next() => state.ExpectedSeq + draft.Count;
            int NewId() => last + draft.Count(c => c.Kind == "buySquad") + 1;
            var towers = Empty(page, "list-tower-cards");
            var squads = Empty(page, "list-squad-cards");
            var owned = Empty(page, "list-owned-squads");
            var cards = new List<(VisualElement card, string type, int cost, string label)>();
            var markers = new List<(Button button, Vector3 point, int id, bool rally)>();
            var previews = new Dictionary<int, GameObject>();
            var hint = Need<Label>(page, "lbl-deploy-hint");
            var dismiss = Choice(hint.parent, vi["battle.dismiss"], () =>
            {
                first = false;
                Remember("deploy");
                refreshDeployment();
            });
            dismiss.style.marginLeft = 18;
            dismiss.style.paddingLeft = dismiss.style.paddingRight = 12;
            dismiss.style.borderTopLeftRadius = dismiss.style.borderTopRightRadius = 14;
            dismiss.style.borderBottomLeftRadius = dismiss.style.borderBottomRightRadius = 14;
            var layout = config.StandardLayout;
            Show(page, "panel-tower-slots", false);
            int Cost(DeploymentCommand command) => command.Kind switch
            {
                "placeTower" => config.Towers.Single(t => t.Id == command.TowerType).Cost,
                "upgradeTower" => config.Upgrade.Cost,
                "buySquad" => config.Squads.Types.Single(t => t.Id == command.SquadType).Cost,
                _ => 0
            };
            int Level(int id) => confirmed.Concat(draft).Count(c => c.SlotId == id);
            void Refresh()
            {
                int remaining = state.Reinforcement - draft.Sum(Cost);
                Set(page, "lbl-deploy-reinforce", remaining + " tiếp viện");
                Set(page, "lbl-reinforce", remaining.ToString());
                Set(page, "lbl-squad-cap", (NewId() - 1) + " đội");
                Set(page, "lbl-rally-target", squad == 0 ? "Chọn tiểu đội" : "Đội " + squad);
                foreach (var (card, type, cost, label) in cards)
                {
                    bool enough = remaining >= cost;
                    card.SetEnabled(enough);
                    card.style.opacity = enough ? 1 : .5f;
                    card.EnableInClassList("battle-selected", type == selected);
                    string price = enough ? cost + " tiếp viện" : string.Format(vi["battle.short"], cost - remaining);
                    if (label == null) ((Button)card).text = "Nâng · " + (enough ? cost.ToString() : price);
                    else Set(card, label, price);
                }
                int available = 0;
                foreach (var (button, point, id, rally) in markers)
                {
                    bool active = rally == squadTab && (rally ? squad > 0 || selected != null :
                        selected != null && BattleTimeline.CanUsePad(config, id, Level(id), selected == "upgrade"));
                    button.SetEnabled(active);
                    if (active) available++;
                    if (rally || !Stage) continue;
                    int level = Level(id);
                    if (previews.TryGetValue(id, out var old) && old)
                    {
                        if (old.name == level.ToString()) continue;
                        Destroy(old);
                    }
                    if (level == 0) continue;
                    var type = confirmed.Concat(draft).First(c => c.SlotId == id).TowerType;
                    string prefab = "PF_Turret_" + char.ToUpperInvariant(type[0]) + type.Split('_')[0].Substring(1) + "_Lv" + level;
                    var preview = Instantiate(Stage.Prefabs.Single(p => p && p.name == prefab), point, Quaternion.identity, models.transform);
                    preview.name = level.ToString();
                    previews[id] = preview;
                }
                positionPads();
                dismiss.style.display = first ? DisplayStyle.Flex : DisplayStyle.None;
                hint.text = selected != null && available == 0 ? vi["battle.none"] :
                    squadTab && (selected != null || squad > 0) ? vi["tutorial.deploy.rally"] :
                    selected == "upgrade" ? vi["battle.upgrade"] :
                    selected != null ? vi[first ? "tutorial.deploy.pad" : "battle.pad"] :
                    draft.Count > 0 ? first ? vi["tutorial.deploy.ready"] : string.Format(vi["battle.pending"], draft.Count) :
                    squadTab ? vi["tutorial.deploy.squad"] : vi[first ? "tutorial.deploy.tower" : "battle.choose"];
                owned.Clear();
                for (int i = 1; i < NewId(); i++)
                {
                    int id = i;
                    var rally = confirmed.Concat(draft).LastOrDefault(c => c.SquadId == id && c.Kind == "setRally");
                    Choice(owned, $"Đội {id} · {(char)('A' + (rally?.RallyPointId ?? 1) - 1)}",
                        () => { selected = null; squad = id; Refresh(); });
                }
            }
            void Select(string type)
            {
                selected = type;
                squad = 0;
                Refresh();
            }
            void Mark(string name, int id, Vector3 point, bool rally)
            {
                var button = Bind(page, name, () =>
                {
                    if (paused || Busy || overlay != null) return;
                    if (rally)
                    {
                        if (selected != null)
                        {
                            squad = NewId();
                            draft.Add(new(Next(), "buySquad", SquadId: squad, SquadType: selected));
                        }
                        draft.Add(new(Next(), "setRally", SquadId: squad, RallyPointId: id));
                    }
                    else if (selected == "upgrade") draft.Add(new(Next(), "upgradeTower", id));
                    else draft.Add(new(Next(), "placeTower", id, selected));
                    Select(null);
                });
                button.ClearClassList();
                button.AddToClassList("battle-pad");
                button.text = rally ? ((char)('A' + id - 1)).ToString() : id.ToString();
                page[0].Insert(0, button);
                markers.Add((button, point, id, rally));
            }
            foreach (var slot in layout.Slots)
                Mark("slot-" + (slot.Id - 1), slot.Id, Stage ? Stage.Feet[slot.Id - 1] : CombatView.Point(slot.Position), false);
            foreach (var rally in layout.RallyPoints)
                Mark("btn-rally-" + "abc"[rally.Id - 1], rally.Id, CombatView.Point(layout.Grid.Center(rally.Cell)), true);
            positionPads = () =>
            {
                foreach (var (button, point, id, rally) in markers)
                {
                    bool visible = button.enabledSelf && !paused && WorldCamera && root.panel != null;
                    if (visible)
                    {
                        var world = point + Vector3.up * (!rally && selected == "upgrade" ? 2 : .35f);
                        var v = WorldCamera.WorldToViewportPoint(world);
                        visible = v.z > 0 && v.x > 0 && v.x < 1 && v.y > 0 && v.y < 1;
                        var pos = RuntimePanelUtils.CameraTransformWorldToPanel(root.panel, world, WorldCamera);
                        button.style.left = pos.x - 22;
                        button.style.top = pos.y - 22;
                    }
                    button.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
                }
            };
            void Tab(bool robots)
            {
                Need<Button>(page, "tab-deploy-squads").EnableInClassList("is-selected", robots);
                Need<Button>(page, "tab-deploy-towers").EnableInClassList("is-selected", !robots);
                Show(page, "list-squad-cards", robots);
                Show(page, "list-tower-cards", !robots);
                Show(page, "panel-rally-bar", robots);
                squadTab = robots;
                Select(null);
            }
            Bind(page, "tab-deploy-towers", () => Tab(false));
            Bind(page, "tab-deploy-squads", () => Tab(true)).text = $"Tiểu đội ({config.Squads.Types.Count})";
            foreach (var t in config.Towers)
                cards.Add((Card(towers, t.Id, t.Cost, 0, () => Select(t.Id)), t.Id, t.Cost, "lbl-unit-cost"));
            foreach (var t in config.Squads.Types)
                cards.Add((Card(squads, t.Id, t.Cost, t.RobotCount, () => Select(t.Id)), t.Id, t.Cost, "lbl-squad-cost"));
            Button DeployAction(VisualElement list, string text, Action click)
            {
                var button = Choice(list, text, click);
                button.AddToClassList("scr-pve__deploy-action");
                button.style.whiteSpace = WhiteSpace.NoWrap;
                return button;
            }
            cards.Add((DeployAction(towers, "", () => Select("upgrade")), "upgrade", config.Upgrade.Cost, null));
            foreach (var list in new[] { squads, towers })
                DeployAction(list, "Xóa lệnh chờ", () =>
                {
                    draft.Clear();
                    Select(null);
                    Show(page, "panel-deploy-error", false);
                });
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
            if (runner != null && WorldCamera && damageText?.panel != null)
            {
                float age = Time.unscaledTime - hitAt;
                if (age > .45f) Need<Label>(page, "lbl-base-hp").RemoveFromClassList("battle-hit");
                if (age > 1)
                {
                    damageText.RemoveFromHierarchy();
                    damageText = null;
                }
                else
                {
                    var layout = runner.State.Layout;
                    var world = CombatView.HallCenter(layout) + Vector3.up * 3;
                    var p = RuntimePanelUtils.CameraTransformWorldToPanel(root.panel, world, WorldCamera);
                    damageText.style.left = p.x - 24;
                    damageText.style.top = p.y - (options.reducedMotion ? 0 : age * 55);
                }
            }
            if (Busy || overlay != null || paused) { view?.Render(); return; }
            if (ScreenId == "SCR-REGION" && Time.unscaledTime >= nextPoll) { _ = Execute(Region, polling: true); return; }
            if (runner == null) return;
            if (view != null) view.Advance(FastForward ? 5 : Time.deltaTime);
            else runner.Advance(FastForward ? 5 : Time.deltaTime);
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
                if (r.TownHallHpAfter > 0 && ScreenId == "SCR-PVE") Banner(vi["battle.complete"]);
            });
        }
    }
}
