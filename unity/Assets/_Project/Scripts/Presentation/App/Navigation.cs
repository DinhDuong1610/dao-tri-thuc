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
        RenderTexture islandBackdrop;

        void SceneBackdrop(VisualElement host, bool map)
        {
            if (!islandBackdrop)
            {
                var cam = WorldCamera;
                if (!cam || SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return;
                var target = cam.targetTexture;
                var position = cam.transform.position;
                var rotation = cam.transform.rotation;
                var active = RenderTexture.active;
                var source = RenderTexture.GetTemporary(768, 432, 24);
                try
                {
                    // Render the existing island once. Downsample to soften distant details.
                    var center = new Vector3(rules.Grid.WidthMm, 0, rules.Grid.HeightMm) * .0005f;
                    var view = Quaternion.Euler(47, 24, 0);
                    cam.transform.SetPositionAndRotation(center - view * Vector3.forward * 72, view);
                    cam.targetTexture = source;
                    cam.Render();
                    islandBackdrop = new RenderTexture(192, 108, 0) { filterMode = FilterMode.Bilinear };
                    Graphics.Blit(source, islandBackdrop);
                }
                finally
                {
                    cam.transform.SetPositionAndRotation(position, rotation);
                    cam.targetTexture = target;
                    RenderTexture.active = active;
                    RenderTexture.ReleaseTemporary(source);
                }
            }
            var image = new Image { image = islandBackdrop, scaleMode = ScaleMode.ScaleAndCrop,
                pickingMode = PickingMode.Ignore };
            image.StretchToParentSize();
            image.style.opacity = map ? .15f : .8f;
            host.Insert(0, image);
        }

        void Login()
        {
            signingOut = EndPilot();
            retry = null;
            finishing = false;
            reconnectCount = 0;
            replayOrigin = null;
            tutorialStep = 0;
            Result = null;
            Page("SCR-LOGIN");
            SceneBackdrop(Need<VisualElement>(page, "root-scr-login"), false);
            Show(page, "lbl-error", false);
            Set(page, "lbl-version", Debug.isDebugBuild ? ClientVersion + " · Dev" : ClientVersion);
            var pin = Need<TextField>(page, "txt-password");
            pin.isPasswordField = true;
            Bind(page, "btn-toggle-password", () => pin.isPasswordField = !pin.isPasswordField);
            pin.RegisterValueChangedCallback(e =>
            {
                var digits = new string(e.newValue.Where(c => c >= '0' && c <= '9').Take(6).ToArray());
                if (digits != e.newValue) pin.SetValueWithoutNotify(digits);
            });
            var username = Need<TextField>(page, "txt-username");
            void Submit()
            {
                if (Busy || overlay != null || !Need<Button>(page, "btn-login").enabledSelf) return;
                var name = username.value.Trim();
                if (name.Length == 0 || pin.value.Length < 4)
                {
                    LoginError(vi["login.error.input"]);
                    return;
                }
                Show(page, "lbl-error", false);
                SignIn(name, pin.value);
            }
            Bind(page, "btn-login", Submit);
            page.RegisterCallback<KeyDownEvent>(e =>
            {
                if (e.keyCode != KeyCode.Return && e.keyCode != KeyCode.KeypadEnter) return;
                e.StopImmediatePropagation();
                Submit();
            }, TrickleDown.TrickleDown);
        }

        void LoginError(string message)
        {
            Set(page, "lbl-error", message);
            Show(page, "lbl-error", true);
        }

        static int RetrySeconds(string details)
        {
            if (string.IsNullOrEmpty(details)) return 0;
            try
            {
                var value = Newtonsoft.Json.Linq.JObject.Parse(details)["retryAfterSeconds"];
                return int.TryParse(value?.ToString(), out int seconds) && seconds > 0 ? seconds : 0;
            }
            catch (Newtonsoft.Json.JsonException) { return 0; }
        }

        void LoginFailure(BackendException error)
        {
            int seconds = error.Code is "RATE_LIMITED" or "ACCOUNT_LOCKED" ? RetrySeconds(error.DetailsJson) : 0;
            if (seconds == 0) { LoginError(Message(error.Code)); return; }
            var button = Need<Button>(page, "btn-login");
            button.SetEnabled(false);
            double until = Time.realtimeSinceStartupAsDouble + seconds;
            IVisualElementScheduledItem timer = null;
            void Tick()
            {
                int left = (int)Math.Ceiling(until - Time.realtimeSinceStartupAsDouble);
                if (left > 0) LoginError(string.Format(vi["login.error.wait"], left));
                else
                {
                    timer.Pause();
                    Show(page, "lbl-error", false);
                    button.SetEnabled(true);
                }
            }
            timer = button.schedule.Execute(Tick).Every(200);
            Tick();
        }

        public void SignIn(string name, string pin)
        {
            bool authenticated = false;
            Run(async () =>
            {
                await signingOut;
                if (!authenticated)
                {
                    var login = await api.LoginAsync(new(name, pin, ClientVersion), Token);
                    session.Save(login.Session);
                    student = login.Student;
                    authenticated = true;
                    StartPilot();
                }
                await LoadHome();
            });
        }

        async Task LoadHome()
        {
            if (!await ReadHome(() => Run(LoadHome))) return;
            if (!Seen("tutorial")) await ReadGuide();
            var prompt = OpenNamePrompt(home, Open);
            if (prompt == null) { await Region(); return; }
            Bind(prompt, "btn-save-name", () => Rename(Need<TextField>(prompt, "txt-island-name").value));
        }

        public static VisualElement OpenNamePrompt(GetIslandResponse island, Func<string, VisualElement> open)
        {
            if (island.Name != null) return null;
            var prompt = open("OVL-ISLAND-NAME");
            Need<TextField>(prompt, "txt-island-name").value = "";
            Show(prompt, "lbl-name-error", false);
            return prompt;
        }

        public void Rename(string name) => SendIsland(new("rename", Name: name), Region);

        Action cancelConfirm;

        void Confirm(string message, Action yes, Action cancel = null)
        {
            var dialog = Open("OVL-CONFIRM");
            Set(dialog, "lbl-confirm-title", "Xác nhận");
            Set(dialog, "lbl-confirm-body", message);
            cancelConfirm = () => { Close(); cancel?.Invoke(); };
            var back = Bind(dialog, "btn-cancel", cancelConfirm);
            dialog.schedule.Execute(back.Focus);
            Bind(dialog, "btn-confirm", () => { Close(); yes(); });
        }

        public static void BindMaterials(VisualElement page, int balance) =>
            Set(page, "lbl-material", balance + " vật liệu");

        void Hud(int balance, Action back)
        {
            Show(page, "chip-wave", false);
            Show(page, "chip-base", false);
            Show(page, "chip-reinforce", false);
            BindMaterials(page, balance);
            page.Q<Label>(className: "c-hud__brand-sub").text = "Khu vực lớp";
            page.Q<Label>(className: "c-hud__back-label").text = ScreenId == "SCR-REGION" ? "VỀ ĐẢO" : "KHU VỰC";
            Bind(page, "btn-settings", Settings);
            Bind(page, "btn-sound", () =>
            {
                options.music = options.effects = !(options.music || options.effects);
                ApplyAudio();
                options.Save(OptionsKey);
            });
            Bind(page, "btn-back", back);
        }

        bool activity;
        Action restoreCamera;
        void RestoreCamera()
        {
            restoreCamera?.Invoke();
            restoreCamera = null;
        }

        void Ocean()
        {
            var cam = WorldCamera;
            var position = cam.transform.position;
            var rotation = cam.transform.rotation;
            var color = cam.backgroundColor;
            var flags = cam.clearFlags;
            restoreCamera = () =>
            {
                cam.transform.SetPositionAndRotation(position, rotation);
                cam.clearFlags = flags;
                cam.backgroundColor = color;
            };
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(.08f, .48f, .64f);

            models = new GameObject("Region islands");
        }

        Transform MapIsland(Vector3 point, bool mine)
        {
            var island = Instantiate(IslandBase, models.transform);
            var renderers = island.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return island.transform;
            Bounds BoundsOfIsland()
            {
                var bounds = renderers[0].bounds;
                foreach (var r in renderers) bounds.Encapsulate(r.bounds);
                return bounds;
            }
            var size = BoundsOfIsland().size;
            island.transform.localScale *= 9f / Mathf.Max(.01f, size.x, size.z);
            island.transform.position += point - BoundsOfIsland().center;
            // Region summaries have no peer layouts. Only the student's full island is available here.
            if (!mine || home == null) return island.transform;
            var bounds = BoundsOfIsland();
            var grid = new GameObject("Region buildings").transform;
            grid.SetParent(island.transform, true);
            float scale = Mathf.Min(bounds.size.x / rules.Grid.WidthMm, bounds.size.z / rules.Grid.HeightMm) * 1000f;
            grid.position = new Vector3(bounds.center.x, bounds.max.y, bounds.center.z)
                - new Vector3(rules.Grid.WidthMm, 0, rules.Grid.HeightMm) * (.0005f * scale);
            foreach (var b in home.Buildings.Where(b => !b.Stored))
            {
                var model = BuildingModels.Spawn(Buildings, BuildingModels.Name(b.Type, b.Level),
                    grid.position + BuildingPoint(b) * scale, grid, b.Rotation * 90);
                model.transform.localScale *= scale;
            }
            return island.transform;
        }

        static string Short(string text, int max) =>
            text.Length <= max ? text : text.Substring(0, max - 1) + "…";

        public static void BindRank(VisualElement rank, RegionIsland row, bool tied = false)
        {
            string name = row.IslandName ?? "Chưa đặt tên";
            var medal = Need<Label>(rank, "lbl-rank");
            medal.text = tied ? "—" : "Hạng " + row.Rank;
            medal.EnableInClassList("c-medal--gold", !tied && row.Rank == 1);
            medal.EnableInClassList("c-medal--silver", !tied && row.Rank == 2);
            medal.EnableInClassList("c-medal--bronze", !tied && row.Rank == 3);
            Set(rank, "lbl-name", Short(row.DisplayName, 20));
            Set(rank, "lbl-island", Short(name, 24));
            rank.tooltip = name + " · " + row.DisplayName;
            Set(rank, "lbl-score", row.BuildScore + " điểm");
            Show(rank, "img-online", row.Online);
        }

        async Task WithLoading(string target, string message, Func<Task> load)
        {
            // Refreshes keep the current screen and its scroll position.
            if (ScreenId == target)
            {
                await load();
                return;
            }

            var previous = page;
            var dialog = overlay;
            var display = previous.style.display;
            var dialogDisplay = dialog?.style.display ?? default;
            // Execute disables the root. Its disabled tint must not reveal the 3D scene.
            var opacity = root.style.opacity;
            root.style.opacity = 1;
            previous.style.display = DisplayStyle.None;
            if (dialog != null) dialog.style.display = DisplayStyle.None;

            var backdrop = new VisualElement { name = target + "-loading" };
            backdrop.StretchToParentSize();
            backdrop.style.backgroundColor = new Color(.08f, .48f, .64f);
            root.Add(backdrop);
            pendingLabel.text = message;
            pendingLabel.BringToFront();
            IVisualElementScheduledItem delay = null;
            if (target == "SCR-REGION")
            {
                delay = backdrop.schedule.Execute(() =>
                {
                    Tree("RegionLoading", backdrop);
                    pendingLabel.style.display = DisplayStyle.None;
                }).StartingIn(LoadingDelayMs);
            }
            try { await load(); }
            finally
            {
                delay?.Pause();
                backdrop.RemoveFromHierarchy();
                root.style.opacity = opacity;
                if (page == previous) previous.style.display = display;
                if (dialog != null && overlay == dialog) dialog.style.display = dialogDisplay;
            }
        }

        Task Region() => WithLoading("SCR-REGION", "Đang tải khu vực lớp…", LoadRegion);

        async Task LoadRegion()
        {
            var snapshot = await api.GetRegionSnapshotAsync(new(0), Token);
            bool refresh = ScreenId == "SCR-REGION" && rig;
            Page("SCR-REGION");
            SceneBackdrop(Need<VisualElement>(page, "root-scr-region"), true);
            Ocean();
            nextPoll = Time.unscaledTime + 4;
            Hud(snapshot.Me.Balance, GoHome);
            Set(page, "lbl-island-name", home.Name);
            Set(page, "lbl-island-level", $"Cấp {home.IslandLevel} · {snapshot.Me.BuildScore} điểm");
            Show(page, "bar-island-level", false);
            Set(page, "lbl-sync-status", snapshot.Region.Name + " · Vừa cập nhật");
            Show(page, "panel-contest-banner", snapshot.ActiveContest?.State == "open");
            Set(page, "lbl-contest-name", snapshot.ActiveContest?.Title);
            Countdown("lbl-contest-time", snapshot.ActiveContest?.ClosesAt, snapshot.ServerTime);
            Bind(page, "btn-open-contest", () => Run(() => LoadContest(snapshot.ActiveContest?.ContestId)));
            var tagsHost = Need<VisualElement>(page, "slot-island-tags");
            int count = snapshot.Islands.Count();
            int columns = Mathf.Min(5, Mathf.Max(1, count));
            int index = 0;
            var sea = new Bounds(new Vector3(500, 0, 500), Vector3.zero);
            var points = new Dictionary<int, Vector3>();
            foreach (var item in snapshot.Islands.OrderBy(i => i.Slot))
            {
                int col = index % columns;
                var point = new Vector3(500 + col * 12, 0, 500 + index / columns * 23 + col % 2 * 9);
                points[item.Slot] = point;
                sea.Encapsulate(new Bounds(point, new Vector3(11, 0, 14)));
                index++;
            }
            if (!refresh) ConfigureCamera(sea, .34f);
            else BindCamera();
            var ranks = Empty(page, "list-leaderboard");
            var ties = snapshot.Islands.GroupBy(i => i.Rank).Where(g => g.Count() > 1)
                .Select(g => g.Key).ToHashSet();
            bool allZero = snapshot.Islands.All(i => i.BuildScore == 0);
            if (allZero)
            {
                var hint = new Label("Chưa ai ghi điểm — làm nhiệm vụ để dẫn đầu!") { name = "lbl-region-empty" };
                hint.AddToClassList("t-body");
                hint.AddToClassList("region-empty");
                ranks.Add(hint);
            }
            foreach (var row in snapshot.Islands.OrderBy(i => i.Rank).ThenBy(i => i.DisplayName))
            {
                bool mine = row.StudentId == student.Id;
                bool tied = allZero || ties.Contains(row.Rank);
                void VisitIsland() { if (mine) Run(Island); else Run(() => Visit(row, tied)); }
                AddSign(tagsHost, row, mine, MapIsland(points[row.Slot], mine), points[row.Slot], VisitIsland, tied);
                var rank = Component(ranks, "RankRow");
                BindRank(rank, row, tied);
                rank.RegisterCallback<ClickEvent>(_ => VisitIsland());
            }
            if (!snapshot.Islands.Any(i => i.StudentId != student.Id))
                ranks.Add(new Label(vi["scr-region.lbl-empty.text"]));
            var feed = Empty(page, "list-activity");
            if (!snapshot.Events.Any()) feed.Add(new Label(vi["region.noActivity"]));
            foreach (var e in snapshot.Events.Reverse())
                feed.Add(new Label(e.DisplayName + " · " + (e.Kind switch
                {
                    "building_built" => "vừa xây công trình",
                    "building_upgraded" => "vừa nâng cấp",
                    "contest_completed" => "đã thi xong",
                    _ => "hoàn thành nhiệm vụ"
                })));
            void Tab(bool events)
            {
                activity = events;
                Need<Button>(page, "tab-leaderboard").EnableInClassList("is-selected", !events);
                Need<Button>(page, "tab-activity").EnableInClassList("is-selected", events);
                Show(page, "list-leaderboard", !events);
                Show(page, "list-activity", events);
            }
            Bind(page, "tab-activity", () => Tab(true));
            Bind(page, "tab-leaderboard", () => Tab(false));
            Tab(activity);
            if (!Seen("tutorial")) Teach(1);
        }

        static VisualElement Empty(VisualElement parent, string id)
        {
            var host = Need<VisualElement>(parent, id);
            host.Clear();
            return host;
        }

        async Task Visit(RegionIsland row, bool tied = false)
        {
            var island = await api.GetIslandAsync(new(row.StudentId), Token);
            Page("SCR-VISIT");
            DrawIsland(island, false);
            BindVisit(page, row, island, vi);
            if (tied) Set(page, "lbl-rank", $"— · {row.BuildScore} điểm");
            var praise = Need<Button>(page, "btn-praise");
            praise.clicked += () =>
            {
                praise.Q<Label>().text = "Đảo đẹp quá!";
                praise.SetEnabled(false);
                Toast("Em vừa khen đảo bạn trên máy này.");
            };
            Bind(page, "btn-back", () => Run(Region));
        }

        public static void BindVisit(VisualElement page, RegionIsland row, GetIslandResponse island,
            IReadOnlyDictionary<string, string> vi)
        {
            Set(page, "lbl-owner-name", vi["scr-visit.lbl-owner-name.format"].Replace("{name}", row.DisplayName)
                .Replace("{island}", island.Name));
            Set(page, "lbl-rank", vi["scr-visit.lbl-rank.format"].Replace("{rank}", row.Rank.ToString())
                .Replace("{score}", row.BuildScore.ToString()));
            Set(page, "lbl-completed", vi["scr-visit.lbl-completed.format"].Replace("{missions}", row.MissionsCompleted.ToString())
                .Replace("{contests}", row.ContestsCompleted.ToString()));
            Set(page, "lbl-visit-banner", vi["scr-visit.lbl-visit-banner.format"].Replace("{name}", row.DisplayName));
            var badges = Empty(page, "list-badges");
            if (row.Badges.Count == 0)
            {
                var empty = new Label("Bạn chưa có huy hiệu nào.") { name = "lbl-badges-empty" };
                empty.AddToClassList("t-body");
                badges.Add(empty);
            }
            foreach (var badge in row.Badges)
            {
                string medal = ContestView.Medal(badge);
                var chip = new Label(medal.Length > 0 ? medal : badge);
                chip.AddToClassList("scr-visit__badge-chip");
                chip.AddToClassList("t-body");
                badges.Add(chip);
            }
        }

        MissionItem mission;
        string lastAssignment;
        int lastMet;

        string MissionProgress(MissionItem item)
        {
            if (start == null || item.AssignmentId != lastAssignment) return "";
            if (item.ActiveAttemptId == start.AttemptId || (item.ActiveAttemptId == null && Result != null))
                return $"Đạt {lastMet}/{start.RequirementCount}";
            return "";
        }

        static string Deadline(string raw) => DateTimeOffset.TryParse(raw, out var date)
            ? $"Hạn {date.ToOffset(TimeSpan.FromHours(7)):dd/MM HH:mm}" : "";

        // Release ships only island and combat configs. EditMode checks these estimates against economy.json.
        public const int LearningMaterials = 80, CombatMaterials = 20, PracticeMaterials = 10;
        Task Missions() => WithLoading("SCR-MISSIONS", "Đang tải nhiệm vụ…", async () =>
            ShowMissions(await api.GetMissionsAsync(new(), Token)));

        void ShowMissions(GetMissionsResponse items)
        {
            Page("SCR-MISSIONS");
            page.Q<Label>(className: "scr-missions__title").text = "DANH SÁCH NHIỆM VỤ";
            page.Q<Label>(className: "c-chip__value").text = home.Balance.ToString();
            Need<Button>(page, "tab-open").text = "Đang mở";
            Need<Button>(page, "tab-done").text = "Đã xong";
            Bind(page, "btn-back", () => Run(Island));
            void Tab(bool done)
            {
                Need<Button>(page, "tab-open").EnableInClassList("is-selected", !done);
                Need<Button>(page, "tab-done").EnableInClassList("is-selected", done);
                var list = Empty(page, "list-missions");
                foreach (var m in items.Items.Where(i => i.Kind == "mission" && i.LearningRewardClaimed == done))
                {
                    mission = m;
                    var card = Component(list, "MissionCard");
                    card.AddToClassList("scr-missions__card-slot");
                    Set(card, "lbl-title", m.Title);
                    string progress = MissionProgress(m);
                    Set(card, "lbl-threshold", progress.Length > 0 ? progress : $"Python · {config.Waves.Count} đợt");
                    Set(card, "lbl-deadline", Deadline(m.DueAt));
                    Set(card, "lbl-state", m.ActiveAttemptId != null ? "Tiếp tục" : done ? "Đã xong" : "Sẵn sàng");
                    Set(card, "lbl-reward-learn", m.LearningRewardClaimed ? "Đã nhận" : "Chưa nhận");
                    Set(card, "lbl-reward-combat", m.CombatRewardClaimed ? "Đã nhận" : "Chưa nhận");
                    card.Q<Label>(className: "c-mission-card__practice").text =
                        m.PracticeAvailable ? "Luyện tập" : "";
                    Bind(card, "btn-open", () => Preview(m));
                }
                foreach (var item in items.Items.Where(i => i.Contest != null &&
                    (i.Contest.State == "finalized" && !i.Contest.MakeupAvailable && i.ActiveAttemptId == null) == done))
                {
                    var card = Component(list, "MissionCard");
                    card.AddToClassList("scr-missions__card-slot");
                    Set(card, "lbl-title", item.Title);
                    Set(card, "lbl-threshold", item.Contest.MakeupAvailable ? ContestView.Makeup : "Contest");
                    Set(card, "lbl-state", item.Contest.State switch
                    {
                        "scheduled" => "Chưa mở", "open" => "Đang mở", "closed" => "Đang chốt",
                        _ => item.Contest.MakeupAvailable ? "Làm bù" : "Đã chốt"
                    });
                    Set(card, "lbl-deadline", Deadline(item.DueAt ?? item.Contest.ClosesAt));
                    Set(card, "lbl-reward-learn", item.LearningRewardClaimed ? "Đã nhận" : "Chưa nhận");
                    Set(card, "lbl-reward-combat", item.CombatRewardClaimed ? "Đã nhận" : "Chưa nhận");
                    card.Q<Label>(className: "c-mission-card__practice").text =
                        item.Contest.State == "scheduled" ? "Thầy cô sẽ mở trên lớp" : "";
                    Bind(card, "btn-open", () => Run(() => LoadContest(item.Contest.ContestId)));
                }
                Show(page, "lbl-empty", list.childCount == 0);
                Show(page, "list-missions", list.childCount != 0);
            }
            Bind(page, "tab-open", () => Tab(false));
            Bind(page, "tab-done", () => Tab(true));
            Tab(items.Items.Count > 0 && !items.Items.Any(i => i.Contest == null ? !i.LearningRewardClaimed :
                i.Contest.State != "finalized" || i.Contest.MakeupAvailable || i.ActiveAttemptId != null));
        }

        public void Preview(MissionItem item = null)
        {
            mission = item ?? mission;
            Page("SCR-MISSION-PREVIEW");
            Set(page, "lbl-mission-title", mission.Title);
            string progress = MissionProgress(mission);
            string deadline = Deadline(mission.DueAt ?? mission.Contest?.ClosesAt);
            Set(page, "lbl-goal", progress.Length > 0 ? progress : "Ôn Python và bảo vệ Nhà chính");
            Set(page, "lbl-waves", $"{config.Waves.Count} đợt" + (deadline.Length > 0 ? " · " + deadline : ""));
            bool practice = mission.Contest == null ? mission.PracticeAvailable :
                !mission.Contest.MakeupAvailable && mission.LearningRewardClaimed;
            Set(page, "lbl-reward-learn", practice
                ? mission.PracticeRewardsLeftToday > 0 ? $"Luyện tập: +{PracticeMaterials} vật liệu" : "Đã hết thưởng hôm nay"
                : mission.LearningRewardClaimed ? "Đã nhận thưởng học" : $"Thưởng học: +{LearningMaterials} vật liệu");
            Set(page, "lbl-reward-combat", practice ? "Luyện tập: +0 vật liệu" :
                mission.CombatRewardClaimed ? "Đã nhận thưởng trận" : $"Thưởng trận: +{CombatMaterials} vật liệu");
            Show(page, "lbl-combat-condition", !practice && !mission.CombatRewardClaimed);
            Show(page, "lbl-learn-condition", !mission.LearningRewardClaimed || practice && mission.PracticeRewardsLeftToday > 0);
            var units = Empty(page, "list-units");
            var row = new VisualElement();
            row.AddToClassList("scr-preview__units-row");
            units.Add(row);
            void Portrait(string id, string family)
            {
                var slot = new VisualElement();
                slot.AddToClassList("scr-preview__unit-slot");
                var picture = new VisualElement();
                picture.AddToClassList("scr-preview__portrait");
                picture.AddToClassList($"pt-{family}-{id.Split('_')[0]}-lv1");
                slot.Add(picture);
                slot.Add(new Label(Unit(id)));
                row.Add(slot);
            }
            foreach (var tower in config.Towers) Portrait(tower.Id, "tower");
            foreach (var squad in config.Squads.Types) Portrait(squad.Id, "robot");
            Bind(page, "btn-back", () =>
            {
                if (mission.Contest == null) Run(Missions);
                else Run(() => LoadContest(mission.Contest.ContestId));
            });
            Bind(page, "btn-start", BeginMission);
        }

        public void GoHome() => Run(Island);
        public void GoMissions() => Run(Missions);
        public void GoRegion() => Run(Region);
    }
}
