#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DaoTriThuc.Application.Ports;
using DaoTriThuc.Domain.Combat.Map;
using DaoTriThuc.Presentation.Combat;
using UnityEngine;
using UnityEngine.UIElements;
using System.Collections;
using System.IO;
namespace DaoTriThuc.Presentation.App
{
    public sealed partial class GameApp
    {
        string capturePath;
        bool regionOnly;
        void BeginCapture()
        {
            var args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "-captureFlow");
            if (index < 0) return;
            UnityEngine.Application.runInBackground = true;
            capturePath = args[index + 1];
            regionOnly = args.Contains("-regionOnly");
            UnityEngine.Application.logMessageReceived += AbortCapture;
            StartCoroutine(PlayThrough(true));
        }

        static void AbortCapture(string message, string trace, LogType type)
        {
            if (type == LogType.Exception) UnityEngine.Application.Quit(1);
        }

        IEnumerator Frame(string id)
        {
            if (capturePath == null) yield break;
            yield return null;
            yield return null;
            yield return new WaitForEndOfFrame();
            if (regionOnly && (!id.StartsWith("Region", StringComparison.Ordinal) || id == "RegionAllZero"))
                yield break;
            if (id is "Island" or "IslandGroupB" or "Repair")
            {
                float right = id == "Repair" ? .64f : 1f;
                foreach (var (_, anchor) in tags)
                {
                    var v = WorldCamera.WorldToViewportPoint(anchor.position);
                    if (v.z <= 0 || v.x <= 0 || v.x >= right || v.y <= 0 || v.y >= 1)
                        throw new InvalidOperationException($"Building outside {id}: {anchor.name}");
                }
            }
            if (id is "BattleOverview" or "HallSiege" or "BaseHit" or "ContestOverview" or "ContestBattle" or "ContestSiege")
                CheckBattleHall(id);
            if (id == "Deploy")
            {
                var actions = Need<VisualElement>(page, "list-tower-cards")
                    .Query<Button>(className: "scr-pve__deploy-action").ToList();
                if (actions.Count != 2 || actions[0].worldBound.xMax >= actions[1].worldBound.xMin ||
                    actions[1].worldBound.xMax > page.worldBound.xMax)
                    throw new InvalidOperationException("Deployment actions overlap or overflow");
            }
            int w = Screen.width, h = Screen.height;
            var image = new Texture2D(w, h, TextureFormat.RGB24, false);
            try
            {
                image.ReadPixels(new Rect(0, 0, w, h), 0, 0, false);
                byte[] pixels = image.GetRawTextureData();
                using var file = File.Create(Path.Combine(capturePath, id + ".rgb"));
                for (int y = h - 1; y >= 0; y--) file.Write(pixels, y * w * 3, w * 3);
            }
            finally { Destroy(image); }
        }

        void CheckBattleHall(string frame)
        {
            var layout = runner.State.Layout;
            var hall = start.Buildings.Single(b => b.Type == "town_hall" && !b.Stored);
            var models = BattleHalls().Where(t => t.gameObject.activeInHierarchy).ToArray();
            if (models.Length != 1 || models[0].name != BuildingModels.Name(hall.Type, hall.Level) + "(Clone)" ||
                layout.TownHallCell != new GridCell(hall.Cell[0], hall.Cell[1]))
                throw new InvalidOperationException($"{frame}: expected one level {hall.Level} hall at {layout.TownHallCell}, found {models.Length}.");

            var planes = GeometryUtility.CalculateFrustumPlanes(WorldCamera);
            var meshes = models[0].GetComponentsInChildren<MeshRenderer>().Where(r =>
                r.enabled && r.isVisible && !r.forceRenderingOff && GeometryUtility.TestPlanesAABB(planes, r.bounds)).ToArray();
            if (meshes.Length == 0) throw new InvalidOperationException($"{frame}: town hall culled.");
            var bounds = meshes[0].bounds;
            foreach (var mesh in meshes) bounds.Encapsulate(mesh.bounds);
            var offset = bounds.center - CombatView.HallCenter(layout);
            if (Mathf.Abs(offset.x) > .25f || Mathf.Abs(offset.z) > .25f)
                throw new InvalidOperationException($"{frame}: town hall offset {offset}.");
        }

        public bool TutorialVerified { get; private set; }
        public bool BuildCatalogVerified { get; private set; }
        public bool VisitVerified { get; private set; }
        public bool Recovered { get; private set; }
        public string RepairedId { get; private set; }
        public int BeforeRepair { get; private set; }
        public int RepairFee { get; private set; }

        void Expect(string id)
        {
            if (Busy || Ui?.name != id)
                throw new InvalidOperationException($"Expected {id}, got {Ui?.name} (busy={Busy})");
        }

        // The first two grants total 18. Spend 11 first, then 7 with the carry-over.
        void PlanDefense()
        {
            void Press(string name)
            {
                var button = Need<Button>(page, name);
                if (!button.enabledInHierarchy) throw new InvalidOperationException("Unavailable " + name);
                using var submit = NavigationSubmitEvent.GetPooled();
                submit.target = button;
                button.SendEvent(submit);
            }
            void Pick(string type)
            {
                var card = Need<VisualElement>(page, type);
                using var click = ClickEvent.GetPooled();
                click.target = card;
                card.SendEvent(click);
            }
            if (state.CurrentWave > 2) return;
            Pick("bolt_tower");
            Press(state.CurrentWave == 1 ? "slot-1" : "slot-4");
            if (state.CurrentWave == 1)
            {
                Pick("cannon_tower");
                Press("slot-3");
            }
            Press("tab-deploy-squads");
            Pick(state.CurrentWave == 1 ? "archer_squad" : "guard_squad");
            Press("btn-rally-a");
            Press("tab-deploy-towers");
            if (draft.Count != (state.CurrentWave == 1 ? 4 : 3))
                throw new InvalidOperationException("Missing map deployment");
        }

        IEnumerator CaptureGrid()
        {
            var grid = runner.State.Layout.Grid;
            float size = grid.CellMm * .001f;
            float w = grid.Columns * size, h = grid.Rows * size;
            rig.enabled = false;
            page.style.visibility = Visibility.Hidden;
            WorldCamera.orthographic = true;
            WorldCamera.orthographicSize = Mathf.Max(h / 2 + 3, (w / 2 + 3) / WorldCamera.aspect);
            WorldCamera.transform.SetPositionAndRotation(new Vector3(w / 2, 65, h / 2), Quaternion.Euler(90, 0, 0));
            var lines = new GameObject("Capture grid");
            void Line(Vector3 from, Vector3 to)
            {
                var line = new GameObject("Grid").AddComponent<LineRenderer>();
                line.transform.SetParent(lines.transform);
                line.sharedMaterial = Stage.Bars;
                line.startColor = line.endColor = new Color(.07f, .21f, .29f, .65f);
                line.widthMultiplier = .042f;
                line.SetPosition(0, from);
                line.SetPosition(1, to);
            }
            for (int i = 0; i <= grid.Columns; i++) Line(new(i * size, 9, 0), new(i * size, 9, h));
            for (int i = 0; i <= grid.Rows; i++) Line(new(0, 9, i * size), new(w, 9, i * size));
            yield return Frame("TopDownGrid");
            Destroy(lines);
            WorldCamera.orthographic = false;
            page.style.visibility = Visibility.Visible;
            rig.enabled = true;
            rig.ResetView();
        }

        // No commands or checkpoints from this replay are sent to the backend.
        IEnumerator CaptureLanding()
        {
            paused = true;
            view.Dispose();
            var empty = state.Waves[0] with { Commands = Array.Empty<DeploymentCommand>() };
            // A real guard building within the hall radius, isolated from the live attempt.
            var siege = start with { Buildings = start.Buildings.Append(
                new IslandBuilding("siege-watch", "watchtower", 1, new[] { 20, 6 }, 0, false)).ToArray() };
            runner = new CombatRunner(BattleReplay.Restore(siege, state with { Waves = new[] { empty } }, config, rules));
            view = CreateBattleView(siege.Buildings);
            ApplyAudio();
            var sim = runner.State;
            var landing = timeline.Landings[0];
            var dock = Stage.Landings.Single(x => x.name == landing.point).transform;
            Show(page, "panel-squad-hud", false);
            Set(page, "lbl-reinforce", sim.ReinforcementRemaining.ToString());
            Progress();
            yield return CaptureGrid();
            var gate = sim.Layout.SpawnPoints.First(s => !s.IsLanding);
            rig.SetView(CombatView.Point(sim.Layout.Grid.Center(gate.Cell)) + Vector3.left * 2, 19, 55);
            view.Advance(1.35);
            yield return Frame("GateEntry");
            view.Advance(1.05);
            bool capturedSiege = false;
            var guard = sim.Structures.Single(s => s.Placement.Id == "siege-watch");
            rig.SetView(dock.position - dock.forward, 24, 0);
            long approach = landing.tick - 1400 / config.TickMs;
            while (!sim.IsFinished && (Tick < landing.tick || sim.TownHallHp == state.BaseHp))
            {
                runner.Advance(config.TickMs / 1000d, view.AfterTick);
                if (!capturedSiege && guard.Hp < guard.MaxHp)
                {
                    capturedSiege = true;
                    rig.SetView(CombatView.Point(guard.Position), 21, 75);
                    yield return Frame("HallSiege");
                    rig.SetView(dock.position - dock.forward, 24, 0);
                }
                if (Tick == approach || Tick == landing.tick)
                {
                    Health(sim.TownHallHp);
                    yield return Frame(Tick == approach ? "BoatsArriving" : "BoatsLanded");
                    if (Tick == landing.tick)
                    {
                        runner.Advance(.45, view.AfterTick);
                        yield return Frame("BoatsDisembarking");
                        runner.Advance(1.65, view.AfterTick);
                        var gap = sim.Layout.SpawnPoints.Single(s => s.Id == landing.point);
                        rig.SetView(CombatView.Point(sim.Layout.Grid.Center(gap.Cell)) - dock.forward * 2, 21, 18);
                        yield return Frame("LandingGap");
                        rig.ResetView();
                    }
                }
                if (Tick % 60 == 0) yield return null;
            }
            if (sim.TownHallHp >= state.BaseHp) throw new InvalidOperationException("Missing hall hit");
            rig.SetView(CombatView.HallCenter(sim.Layout), 38, 0);
            Health(sim.TownHallHp);
            yield return Frame("BaseHit");
            rig.ResetView();
        }

        // Stop on a real contact, keeping Update from stepping past it during ReadPixels.
        IEnumerator CaptureFight(int wave)
        {
            paused = true;
            if (wave == 1 && capturePath != null)
            {
                yield return Frame("WaveBanner");
                Need<Label>(page, "lbl-wave-banner").parent.style.display = DisplayStyle.None;
            }
            long robot = -100, tower = -100;
            bool archers = false, chased = false;
            var sim = runner.State;
            while (!sim.IsFinished)
            {
                runner.Advance(config.TickMs / 1000d, s =>
                {
                    view?.AfterTick(s);
                    CombatContacts.Read(s, (id, _) =>
                    {
                        if (s.Towers.Any(t => t.EntityId == id)) tower = s.TickCount;
                        else robot = s.TickCount;
                    });
                });
                if (sim.IsFinished) break;
                if (capturePath != null && wave == 1 && !chased)
                {
                    var moving = sim.Squads.SelectMany(s => s.Robots).FirstOrDefault(r =>
                        r.Hp > 0 && !r.Position.Equals(runner.Previous(r)) && Tick > 20);
                    if (moving != null)
                    {
                        chased = true;
                        rig.SetView(CombatView.Point(moving.Position), 20, 15);
                        yield return Frame("SquadChase");
                        rig.ResetView();
                    }
                }
                if (wave == 1 && !archers && robot == Tick)
                {
                    archers = true;
                    yield return Frame("Archers");
                }
                // Separate lanes can engage at different times. Capture an actual hit
                // once both defender types have attacked, even if the first lane is clear.
                if (Math.Min(tower, robot) > 0 && Math.Max(tower, robot) == Tick && sim.Enemies.Count > 0)
                {
                    Health(sim.TownHallHp);
                    if (wave == 1)
                    {
                        yield return Frame("BattleOverview");
                        if (capturePath != null)
                        {
                            var target = sim.Enemies.OrderBy(e => e.Position.X).First();
                            rig.SetView(CombatView.Point(target.Position), 42, 0);
                            yield return Frame("BattleHud");
                            rig.ResetView();
                        }
                    }
                    yield return Frame(wave == 1 ? "Battle" : "Battle2");
                    paused = false;
                    yield break;
                }
                if (Tick % 40 == 0) yield return null;
            }
            throw new InvalidOperationException($"No combat frame for wave {wave}");
        }

        public IEnumerator PlayThrough(bool interrupt)
        {
            yield return new WaitUntil(() => !Busy && ScreenId == "SCR-LOGIN");
            Latency = 0;
            yield return Frame("Login");
            yield return Frame("LoginScene");
            if (capturePath != null || interrupt)
            {
                var pin = Need<TextField>(page, "txt-password");
                var submit = Need<Button>(page, "btn-login");
                Need<TextField>(page, "txt-username").value = "demo";
                void Enter()
                {
                    using var key = KeyDownEvent.GetPooled(new Event { type = EventType.KeyDown, keyCode = KeyCode.Return });
                    key.target = pin;
                    pin.SendEvent(key);
                }
                pin.value = "0a12!3";
                if (pin.value != "0123" || !pin.isPasswordField) throw new InvalidOperationException("Invalid PIN filter");
                pin.value = "123";
                Enter();
                if (Need<Label>(page, "lbl-error").text != vi["login.error.input"])
                    throw new InvalidOperationException("Short PIN accepted");
                pin.value = "1234";
                Latency = 100;
                mock.FailNextCall("INVALID_CREDENTIALS");
                Enter();
                if (!Busy || submit.enabledInHierarchy) throw new InvalidOperationException("Login still enabled");
                yield return new WaitUntil(() => !Busy);
                Latency = 0;
                Expect("SCR-LOGIN");
                if (Need<Label>(page, "lbl-error").text != vi["error.INVALID_CREDENTIALS"])
                    throw new InvalidOperationException("Missing login error");
                yield return Frame("LoginError");
                mock.FailNextWithDetails("RATE_LIMITED", "{\"retryAfterSeconds\":1}");
                Enter();
                if (submit.enabledInHierarchy) throw new InvalidOperationException("Missing login cooldown");
                double deadline = Time.realtimeSinceStartupAsDouble + 5;
                yield return new WaitUntil(() => submit.enabledInHierarchy || Time.realtimeSinceStartupAsDouble >= deadline);
                if (!submit.enabledInHierarchy) throw new InvalidOperationException("Login cooldown did not expire");
            }
            preferenceScope = "flow." + Guid.NewGuid().ToString("N") + ".";
            SignIn("demo", "1234");
            Expect("OVL-ISLAND-NAME");
            PlayerPrefs.DeleteKey(AccountKey("tutorial"));
            PlayerPrefs.DeleteKey(AccountKey("deploy"));
            Rename("Đảo Sao");
            for (int step = 1; step <= 5; step++)
            {
                Expect("OVL-TUTORIAL");
                if (tutorialStep != step || ScreenId != (step == 1 ? "SCR-REGION" : "SCR-ISLAND") ||
                    Need<Label>(overlay, "lbl-step-title").text != vi[$"tutorial.step{step}.title"] || Seen("tutorial"))
                    throw new InvalidOperationException("Tutorial step " + step);
                if (step is 1 or 3)
                {
                    if (capturePath != null) yield return new WaitForSecondsRealtime(.15f);
                    yield return Frame("Tutorial" + step);
                }
                AdvanceTutorial();
            }
            Expect("SCR-ISLAND");
            TutorialVerified = Seen("tutorial");
            if (!TutorialVerified) throw new InvalidOperationException("Missing tutorial flag");
            Settings();
            Expect("OVL-SETTINGS");
            yield return Frame("Settings");
            Credits();
            Expect("OVL-CREDITS");
            if (Need<ScrollView>(overlay, "list-credits").childCount < 3)
                throw new InvalidOperationException("Missing OFL credits");
            yield return Frame("Credits");
            Settings();
            Replay();
            Expect("OVL-TUTORIAL");
            FinishTutorial(true);
            Expect("SCR-ISLAND");
            GoRegion();
            Expect("SCR-REGION");
            Run(async () =>
            {
                var region = await api.GetRegionSnapshotAsync(new(0), Token);
                await Visit(region.Islands.First(i => i.StudentId != student.Id), tied: true);
            });
            Expect("SCR-VISIT");
            VisitVerified = page.Query<Button>().ToList().Select(button => button.name).SequenceEqual(new[] { "btn-back", "btn-praise" })
                && page.Q("chip-material") == null && tags.Count > 0;
            if (!VisitVerified) throw new InvalidOperationException("Invalid public island");
            Need<Label>(page, "lbl-badges-empty");
            yield return Frame("Visit");
            yield return Frame("VisitEmpty");
            bool slowRegion = capturePath != null || interrupt;
            if (slowRegion) Latency = 1800;
            GoRegion();
            if (root.Q("RegionLoading") != null) throw new InvalidOperationException("Immediate loading flash");
            if (slowRegion)
            {
                yield return new WaitUntil(() => root.Q("RegionLoading") != null || !Busy);
                var loading = Need<VisualElement>(root, "SCR-REGION-loading");
                Need<VisualElement>(loading, "RegionLoading");
                if (page.style.display.value != DisplayStyle.None)
                    throw new InvalidOperationException("Previous screen visible during region loading");
                yield return Frame("RegionLoading");
                yield return new WaitUntil(() => !Busy);
                if (root.Q("RegionLoading") != null) throw new InvalidOperationException("Loading view still attached");
                Latency = 0;
            }
            Expect("SCR-REGION");
            captureHover = capturePath != null;
            hover = null;
            Need<Label>(page, "lbl-region-empty");
            yield return Frame("Region");
            yield return Frame("RegionAllZero");
            if (capturePath != null)
            {
                nextPoll = Time.unscaledTime + 30;
                rig.SetView(rig.Center, rig.Overview * 1.28f, 0);
                yield return Frame("RegionFar");
                rig.SetView(signs[0].Point, rig.Overview * .48f, 0);
                yield return Frame("RegionZoom");
                hover = HitIsland(WorldCamera.ScreenPointToRay(WorldCamera.WorldToScreenPoint(signs[0].Point)));
                if (hover != signs[0]) throw new InvalidOperationException("Region hit test failed");
                yield return new WaitForSecondsRealtime(.25f);
                yield return Frame("RegionHover");
                if (regionOnly)
                {
                    var request = api.GetRegionSnapshotAsync(new(0), Token);
                    yield return new WaitUntil(() => request.IsCompleted);
                    var snapshot = request.GetAwaiter().GetResult();
                    foreach (int count in new[] { 6, 16 })
                    {
                        var rows = snapshot.Islands.ToList();
                        for (int i = rows.Count + 1; i <= count; i++)
                            rows.Add(rows[1] with { Slot = i, StudentId = "capture-" + i,
                                IslandName = "Đảo San Hô " + i, DisplayName = "Bạn " + i });
                        ShowRegion(snapshot with { Islands = rows });
                        nextPoll = float.PositiveInfinity;
                        yield return Frame("Region" + count);
                        rig.SetView(rig.Center, rig.Overview * 1.28f, 0);
                        yield return Frame("RegionFar" + count);
                        rig.SetView(signs[0].Point, rig.Overview * .48f, 0);
                        yield return Frame("RegionZoom" + count);
                        hover = signs[0];
                        yield return new WaitForSecondsRealtime(.25f);
                        yield return Frame("RegionHover" + count);
                    }
                    UnityEngine.Application.Quit(0);
                    yield break;
                }
                captureHover = false;
            }
            GoHome();
            Expect("SCR-ISLAND");
            if (tags.Count != home.Buildings.Count(b => !b.Stored))
                throw new InvalidOperationException("Missing island model");
            yield return Frame("Island");
            yield return Frame("IslandGoal");
            if (capturePath != null)
            {
                rig.SetView(rig.Center, rig.Overview, 38);
                yield return Frame("IslandRotated");
                rig.SetView(tags[0].anchor.position, rig.Overview * .4f, 38);
                yield return Frame("IslandZoomClose");
                rig.ResetView();
            }
            BuildPanel();
            yield return null;
            BuildCatalogVerified = !Need<Button>(overlay, "btn-confirm-build").enabledSelf &&
                rules.Catalog.Values.Where(t => t.Category != "essential").Select(t => t.Type).All(type =>
                {
                    var card = Need<Button>(overlay, "build-" + type);
                    var icon = card.Q<VisualElement>(className: "build-icon");
                    return icon != null && icon.ClassListContains("pt-building-" + type.Replace('_', '-'));
                });
            if (!BuildCatalogVerified) throw new InvalidOperationException("Invalid group B catalog or dock preview");
            bool ImagesReady() => rules.Catalog.Values.Where(t => t.Category != "essential").All(entry =>
            {
                var img = Need<Button>(overlay, "build-" + entry.Type).Q<VisualElement>(className: "build-icon").resolvedStyle.backgroundImage;
                return img.texture != null || img.sprite != null;
            });
            for (int wait = 0; wait < 30 && !ImagesReady(); wait++) yield return null;
            foreach (var entry in rules.Catalog.Values.Where(t => t.Category != "essential"))
            {
                var card = Need<Button>(overlay, "build-" + entry.Type);
                var icon = card.Q<VisualElement>(className: "build-icon");
                var image = icon.resolvedStyle.backgroundImage;
                if ((image.texture == null && image.sprite == null) || card.Q(className: "build-status") == null)
                    throw new InvalidOperationException("Missing build image or status: " + entry.Type);
            }
            yield return Frame("BuildPanel");
            Need<ScrollView>(overlay, "list-catalog").ScrollTo(Need<Button>(overlay, "build-windmill"));
            yield return Frame("BuildPortraits");
            Close();
            ShowMissions(new GetMissionsResponse(Array.Empty<MissionItem>()));
            yield return Frame("MissionsEmpty");
            GoMissions();
            Expect("SCR-MISSIONS");
            yield return Frame("Missions");
            Preview();
            Expect("SCR-MISSION-PREVIEW");
            yield return Frame("Preview");
            BeginMission();
            Expect("SCR-PVE");
            yield return Frame("Question");
            void PressAction(string name)
            {
                var button = Need<Button>(Ui, name);
                if (!button.enabledInHierarchy) throw new InvalidOperationException("Disabled " + name);
                using var action = NavigationSubmitEvent.GetPooled();
                action.target = button;
                button.SendEvent(action);
            }
            if (capturePath != null || interrupt)
            {
                yield return Frame("QuestionShort");
                var field = Need<TextField>(page, "txt-short-answer");
                field.value = " ";
                if (Need<Button>(page, "btn-submit-answer").enabledSelf)
                    throw new InvalidOperationException("Blank answer enabled");
                field.value = "7";
                using var enter = KeyDownEvent.GetPooled(new Event { type = EventType.KeyDown, keyCode = KeyCode.Return });
                enter.target = field;
                field.SendEvent(enter);
                if (!Feedback || !Need<VisualElement>(page, "panel-feedback").ClassListContains("c-feedback--wrong"))
                    throw new InvalidOperationException("Enter did not submit wrong answer");
                yield return Frame("FeedbackWrong");
                Recover();
                yield return Frame("QuestionCode");
            }
            string[] answers = { "6", "5", "5", "4.0", "3", "1", "8", "14" };
            for (int step = 0; step < 24 && Result == null; step++)
            {
                if (state.PendingQuestion is PendingQuestion q)
                {
                    if (q.Kind == "shortAnswer") Submit(new Answer(Text: answers[state.Results.Count]));
                    else
                    {
                        PressAction("btn-answer-a");
                        PressAction("btn-submit-answer");
                    }
                    if (!Feedback) throw new InvalidOperationException("Missing feedback");
                    if (capturePath != null && step == 0)
                    {
                        yield return new WaitForSecondsRealtime(.25f);
                        yield return Frame("FeedbackCorrect");
                    }
                    Recover();
                }
                else if (state.Phase == "deploying")
                {
                    FastForward = false;
                    if (state.CurrentWave == 1)
                    {
                        var card = Need<VisualElement>(page, "bolt_tower");
                        using var click = ClickEvent.GetPooled();
                        click.target = card;
                        card.SendEvent(click);
                        yield return Frame("DeployPads");
                    }
                    PlanDefense();
                    if (state.CurrentWave == 1) yield return Frame("Deploy");
                    Launch();
                    if (runner == null) throw new InvalidOperationException("Missing confirmed wave");
                    Pause(true);
                    long beforePause = Tick;
                    yield return null;
                    if (Tick != beforePause) throw new InvalidOperationException("Wave advanced while paused");
                    Pause(false);
                    if (state.CurrentWave <= 2) yield return CaptureFight(state.CurrentWave);
                    if (interrupt && !Recovered)
                    {
                        if (capturePath != null) yield return CaptureLanding();
                        string id = state.AttemptId;
                        int wave = state.CurrentWave;
                        FailNext();
                        Recover();
                        if (OverlayId != "OVL-RECONNECT") throw new InvalidOperationException("Reconnect expected");
                        yield return Frame("Reconnect");
                        RetryConnection();
                        Recovered = overlay == null && state.AttemptId == id && state.CurrentWave == wave && Tick == 0 && runner != null;
                    }
                    FastForward = true;
                    yield return new WaitUntil(() => runner == null && !Busy);
                }
                else throw new InvalidOperationException(state.Phase);
            }
            FastForward = false;
            Expect("SCR-RESULT");
            yield return Frame("Result");
            if (capturePath != null)
            {
                if (Result.Combat.Outcome != "lost") throw new InvalidOperationException("Expected demo defeat");
                yield return Frame("ResultLose");
                // Preview the alternate outcome without changing the mock wallet or replay.
                var actual = Result;
                Result = actual with
                {
                    Combat = new FinishedCombat("won", config.BaseHp),
                    Repair = Array.Empty<RepairQuote>(),
                    Rewards = actual.Rewards.Append(new FinishedReward("combat_first", CombatMaterials)).ToArray(),
                    Balance = actual.Balance + CombatMaterials
                };
                Results();
                yield return Frame("ResultWin");
                Result = actual;
                Results();
            }
            PressAction(interrupt ? "btn-repair-now" : "btn-home");
            Expect("OVL-REWARD");
            if (capturePath != null) yield return new WaitForSecondsRealtime(.9f);
            yield return Frame("Reward");
            PressAction("btn-reward-ok");
            if (!interrupt) Repairs();
            Expect("PNL-REPAIR");
            yield return Frame("Repair");
            yield return Frame("RepairPanel");
            var damaged = home.Buildings.First(b => b.RepairCost > 0);
            RepairedId = damaged.Id;
            RepairFee = damaged.RepairCost;
            BeforeRepair = home.Balance.Value;
            RepairOne(RepairedId);
            if (home.Balance != BeforeRepair - RepairFee || home.Buildings.Single(b => b.Id == RepairedId).Status != "intact"
                || (interrupt && !Recovered)) throw new InvalidOperationException("Flow validation failed");
            if (capturePath != null)
            {
                // Move the real storehouse into guard range before the contest snapshot.
                var storage = home.Buildings.Single(b => b.Type == "storage");
                var move = new IslandPlacement(rules, Snapshot(), home.Balance.Value, storage.Type, storage.Id);
                move.Preview(new GridCell(19, 6), 0);
                SendIsland(move.Drop() ?? throw new InvalidOperationException("Cannot move contest storehouse."));
                Run(Contest);
                Expect("SCR-CONTEST");
                yield return Frame("Contest");
                yield return Frame("ContestNotOpen");
                mock.OpenContest(demoPeers: true);
                Run(Contest);
                Expect("SCR-CONTEST");
                if (Need<Label>(page, "lbl-contest-state").text != "Đang mở")
                    throw new InvalidOperationException("Contest did not open.");
                yield return Frame("ContestOpen");
                PressAction("btn-start-attempt");
                Expect("SCR-MISSION-PREVIEW");
                yield return Frame("ContestPreview");
                BeginMission();
                for (int i = 0; i < 6 && state.PendingQuestion is PendingQuestion question; i++)
                {
                    if (question.Kind == "shortAnswer") Submit(new Answer(Text: answers[state.Results.Count]));
                    else
                    {
                        PressAction("btn-answer-a");
                        PressAction("btn-submit-answer");
                    }
                    Recover();
                }
                FastForward = false;
                Launch();
                if (start.Mode != AttemptModes.Contest || runner == null ||
                    !runner.State.Layout.Structures.Any(s => home.Buildings.Any(b => b.Id == s.Id)))
                    throw new InvalidOperationException("Contest did not load the student's island.");
                yield return new WaitUntil(() => Tick >= 30);
                paused = true;
                var battle = runner.State;
                var store = battle.Structures.Single(s => s.Placement.Id == storage.Id);
                int before = store.Hp;
                yield return Frame("ContestOverview");
                rig.SetView(CombatView.HallCenter(battle.Layout), 24, 30);
                yield return Frame("ContestBattle");
                while (!battle.IsFinished && store.Hp == before)
                {
                    runner.Advance(config.TickMs / 1000d, view.AfterTick);
                    if (Tick % 60 == 0) yield return null;
                }
                if (store.Hp >= before) throw new InvalidOperationException("Missing contest storehouse hit.");
                Health(battle.TownHallHp);
                Progress();
                rig.SetView(CombatView.Point(store.Position), 22, 55);
                yield return Frame("ContestSiege");
                paused = false;
                mock.CloseContest();
                Run(Contest);
                Expect("SCR-CONTEST");
                if (Need<Label>(page, "lbl-contest-state").text != "Đã đóng · Đã chốt")
                    throw new InvalidOperationException("Contest was not finalized.");
                yield return Frame("ContestClosed");
                GoHome();
                Expect("SCR-ISLAND");
                // Use earned materials and a confirmed upgrade to show a non-zero score.
                SendIsland(new("upgrade", BuildingId: storage.Id), Region);
                Expect("SCR-REGION");
                if (home.BuildScore <= 0) throw new InvalidOperationException("Upgrade did not change score");
                yield return Frame("RegionUpgraded");
                mock.SeedShowcaseBuildings();
                GoHome();
                Expect("SCR-ISLAND");
                yield return Frame("IslandGroupB");
                var library = tags.Single(t => t.building.Type == "library");
                var pointer = WorldCamera.WorldToScreenPoint(library.anchor.position + Vector3.up * .5f);
                if (IslandUiBlocks(pointer)) throw new InvalidOperationException("UI blocks library");
                var ray = WorldCamera.ScreenPointToRay(pointer);
                if (!rig.OverModel(ray)) throw new InvalidOperationException("Rig missed building");
                if (Hit(ray) != library.building) throw new InvalidOperationException("Library ray missed");
                Highlight(library.building, false);
                yield return Frame("Hover");
                selected = library.building;
                Highlight(selected, true);
                var rigGridCenter = rig.Center;
                rig.SetView(library.anchor.position, rig.Overview * .62f, 30);
                yield return Frame("Selected");
                rig.SetView(rigGridCenter, rig.Overview * .85f, 20);
                BeginPlacement(selected.Type, selected, true);
                placement.Preview(new GridCell(9, 6), 0);
                RefreshPreview();
                if (!placement.Result.Valid) throw new InvalidOperationException("Invalid drag: " + verdict.text);
                yield return Frame("DragValid");
                placement.Preview(new GridCell(21, 6), 1);
                RefreshPreview();
                if (placement.Result.Valid) throw new InvalidOperationException("Town hall overlap accepted");
                yield return Frame("DragInvalid");
                ClearInteraction();
                if (!library.anchor.gameObject.activeSelf) throw new InvalidOperationException("Cancel lost model");
                BeginPlacement("tree");
                placement.Preview(new GridCell(10, 5), 0);
                RefreshPreview();
                if (!placement.Result.Valid) throw new InvalidOperationException("Invalid build: " + verdict.text);
                yield return Frame("PlaceNew");
                int version = home.LayoutVersion;
                DropBuilding();
                DropBuilding();
                yield return new WaitUntil(() => !Busy);
                if (home.LayoutVersion != version + 1 || !home.Buildings.Any(b => b.Type == "tree"))
                    throw new InvalidOperationException("Build did not commit exactly once");
                yield return new WaitForSecondsRealtime(.8f);
                BuildPanel();
                yield return null;
                Need<ScrollView>(overlay, "list-catalog").ScrollTo(Need<Button>(overlay, "build-dock_grand"));
                yield return Frame("BuildGroupB");
                Close();
                UnityEngine.Application.logMessageReceived -= AbortCapture;
                ResetFlowPrefs();
                UnityEngine.Application.Quit(0);
            }
            ResetFlowPrefs();
        }

        void ResetFlowPrefs()
        {
            PlayerPrefs.DeleteKey(AccountKey("tutorial"));
            PlayerPrefs.DeleteKey(AccountKey("deploy"));
            PlayerPrefs.DeleteKey(OptionsKey);
        }
    }
}
#endif
