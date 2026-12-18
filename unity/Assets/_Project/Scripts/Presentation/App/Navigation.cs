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
        void Login()
        {
            session.Clear();
            Page("SCR-LOGIN");
            Show(page, "lbl-error", false);
            Set(page, "lbl-version", Debug.isDebugBuild ? ClientVersion + " · Dev" : ClientVersion);
            var pin = Need<TextField>(page, "txt-password");
            pin.isPasswordField = true;
            Bind(page, "btn-toggle-password", () => pin.isPasswordField = !pin.isPasswordField);
            Bind(page, "btn-login", () =>
            {
                var name = Need<TextField>(page, "txt-username").value.Trim();
                if (name.Length == 0 || pin.value.Length == 0) { Show(page, "lbl-error", true); return; }
                SignIn(name, pin.value);
            });
        }

        public void SignIn(string name, string pin) => Run(async () =>
        {
            var login = await api.LoginAsync(new(name, pin, ClientVersion), Token);
            session.Save(login.Session);
            student = login.Student;
            home = await api.GetIslandAsync(new(student.Id), Token);
            if (home.Name != null) { await Region(); return; }
            var prompt = Open("OVL-ISLAND-NAME");
            Need<TextField>(prompt, "txt-island-name").value = "";
            Show(prompt, "lbl-name-error", false);
            Bind(prompt, "btn-save-name", () => Rename(Need<TextField>(prompt, "txt-island-name").value));
        });

        public void Rename(string name) => SendIsland(new("rename", Name: name), Region);

        void Confirm(string message, Action yes)
        {
            var dialog = Open("OVL-CONFIRM");
            Set(dialog, "lbl-confirm-title", "Xác nhận");
            Set(dialog, "lbl-confirm-body", message);
            Bind(dialog, "btn-cancel", Close);
            Bind(dialog, "btn-confirm", () => { Close(); yes(); });
        }

        void Settings()
        {
            var settings = Open("OVL-SETTINGS");
            Set(settings, "lbl-account", student.DisplayName);
            Bind(settings, "btn-close", Close);
            Bind(settings, "btn-logout", Login);
            Bind(settings, "btn-quit", () => Confirm("Thoát trò chơi?", () => UnityEngine.Application.Quit()));
            foreach (var id in new[] {"tgl-music","sld-music","tgl-reduce-motion","btn-replay-tutorial","btn-credits",
                "dd-quality","dd-resolution","dd-window-mode"}) Show(settings, id, false);
            var volume = Need<Slider>(settings, "sld-sfx");
            var sound = Need<Toggle>(settings, "tgl-sfx");
            sound.label = "Âm lượng chung";
            sound.value = AudioListener.volume > 0;
            volume.value = AudioListener.volume * 100;
            volume.RegisterValueChangedCallback(e => AudioListener.volume = sound.value ? e.newValue / 100 : 0);
            sound.RegisterValueChangedCallback(e =>
            {
                if (e.newValue && volume.value == 0) volume.value = 75;
                AudioListener.volume = e.newValue ? volume.value / 100 : 0;
            });
        }

        void Hud(int balance, Action back)
        {
            Show(page, "chip-wave", false);
            Show(page, "chip-base", false);
            Show(page, "chip-reinforce", false);
            Set(page, "lbl-material", balance + " vật liệu");
            page.Q<Label>(className: "c-hud__brand-sub").text = "Khu vực lớp";
            page.Q<Label>(className: "c-hud__back-label").text = "KHU VỰC";
            Bind(page, "btn-settings", Settings);
            Bind(page, "btn-sound", () => AudioListener.volume = AudioListener.volume > 0 ? 0 : .75f);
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
            cam.transform.SetPositionAndRotation(new Vector3(500, 200, 500), Quaternion.Euler(55, 325, 0));
            models = new GameObject("Region islands");
        }

        void MapIsland(float u, float v)
        {
            var cam = WorldCamera;
            var island = Instantiate(IslandBase, models.transform);
            var renderers = island.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return;
            Bounds BoundsOfIsland()
            {
                var bounds = renderers[0].bounds;
                foreach (var r in renderers) bounds.Encapsulate(r.bounds);
                return bounds;
            }
            Vector3 Point(float x) => cam.ViewportToWorldPoint(new Vector3(x, v, 40));
            var size = BoundsOfIsland().size;
            island.transform.localScale *= Vector3.Distance(Point(0), Point(.16f)) / Mathf.Max(.01f, size.x, size.z);
            island.transform.position += Point(u) - BoundsOfIsland().center;
        }

        static string Short(string text, int max) =>
            text.Length <= max ? text : text.Substring(0, max - 1) + "…";

        public static void BindRank(VisualElement rank, RegionIsland row)
        {
            string name = row.IslandName ?? "Chưa đặt tên";
            var medal = Need<Label>(rank, "lbl-rank");
            medal.text = "Hạng " + row.Rank;
            medal.EnableInClassList("c-medal--gold", row.Rank == 1);
            medal.EnableInClassList("c-medal--silver", row.Rank == 2);
            medal.EnableInClassList("c-medal--bronze", row.Rank == 3);
            Set(rank, "lbl-name", Short(row.DisplayName, 20));
            Set(rank, "lbl-island", Short(name, 24));
            rank.tooltip = name + " · " + row.DisplayName;
            Set(rank, "lbl-score", row.BuildScore + " điểm");
            Show(rank, "img-online", row.Online);
        }

        async Task Region()
        {
            var snapshot = await api.GetRegionSnapshotAsync(new(0), Token);
            Page("SCR-REGION");
            Ocean();
            nextPoll = Time.unscaledTime + 4;
            Hud(snapshot.Me.Balance, () => Confirm("Đăng xuất?", Login));
            Set(page, "lbl-sync-status", snapshot.Region.Name + " · Vừa cập nhật");
            Show(page, "panel-contest-banner", snapshot.ActiveContest?.State == "open");
            Set(page, "lbl-contest-name", snapshot.ActiveContest?.Title);
            Countdown("lbl-contest-time", snapshot.ActiveContest?.ClosesAt, snapshot.ServerTime);
            Bind(page, "btn-open-contest", () => Run(Contest));
            var tagsHost = Need<VisualElement>(page, "slot-island-tags");
            var ranks = Empty(page, "list-leaderboard");
            foreach (var row in snapshot.Islands.OrderBy(i => i.Rank).ThenBy(i => i.DisplayName))
            {
                bool mine = row.StudentId == student.Id;
                void VisitIsland() { if (mine) Run(Island); else Run(() => Visit(row)); }
                string name = row.IslandName ?? "Chưa đặt tên";
                var tag = Choice(tagsHost, (mine ? "★ " : "") + Short(name, 24) + "\n" +
                    Short(row.DisplayName, 20) + "\nHạng " + row.Rank + (row.Online ? " · Đang chơi" : ""), VisitIsland);
                tag.tooltip = name + " · " + row.DisplayName;
                tag.style.fontSize = 15;
                tag.style.position = Position.Absolute;
                float x = .115f + (row.Slot - 1) * .20f;
                float y = row.Slot % 2 == 0 ? .36f : .60f;
                MapIsland(x, 1 - y);
                tag.style.left = Length.Percent(100 * x - 9);
                tag.style.width = Length.Percent(18);
                tag.style.top = Length.Percent(100 * y + 6);
                tag.style.paddingTop = tag.style.paddingBottom = 14;
                if (mine) tag.style.backgroundColor = new Color(.04f, .48f, .36f);
                var rank = Component(ranks, "RankRow");
                BindRank(rank, row);
                rank.RegisterCallback<ClickEvent>(_ => VisitIsland());
            }
            var feed = Empty(page, "list-activity");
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
        }

        static VisualElement Empty(VisualElement parent, string id)
        {
            var host = Need<VisualElement>(parent, id);
            host.Clear();
            return host;
        }

        async Task Visit(RegionIsland row)
        {
            var island = await api.GetIslandAsync(new(row.StudentId), Token);
            Page("SCR-VISIT");
            DrawIsland(island, false);
            Set(page, "lbl-owner-name", row.DisplayName + " · " + island.Name);
            Set(page, "lbl-rank", "Hạng " + row.Rank);
            Set(page, "lbl-completed", row.MissionsCompleted + " nhiệm vụ");
            Set(page, "lbl-visit-banner", "Đang thăm đảo · Chỉ xem");
            var badges = Empty(page, "list-badges");
            foreach (var badge in row.Badges) badges.Add(new Label(badge));
            Bind(page, "btn-back", () => Run(Region));
        }

        MissionItem mission;
        async Task Missions()
        {
            var items = await api.GetMissionsAsync(new(), Token);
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
                    Set(card, "lbl-threshold", "Python · 3 đợt");
                    Set(card, "lbl-deadline", m.DueAt ?? "");
                    Set(card, "lbl-state", m.ActiveAttemptId != null ? "Tiếp tục" : done ? "Đã xong" : "Sẵn sàng");
                    Set(card, "lbl-reward-learn", m.LearningRewardClaimed ? "Đã nhận" : "Chưa nhận");
                    Set(card, "lbl-reward-combat", m.CombatRewardClaimed ? "Đã nhận" : "Chưa nhận");
                    card.Q<Label>(className: "c-mission-card__practice").text = "";
                    Bind(card, "btn-open", () => Preview(m));
                }
                Show(page, "lbl-empty", list.childCount == 0);
            }
            Bind(page, "tab-open", () => Tab(false));
            Bind(page, "tab-done", () => Tab(true));
            Tab(!items.Items.Any(i => i.Kind == "mission" && !i.LearningRewardClaimed));
        }

        public void Preview(MissionItem item = null)
        {
            mission = item ?? mission;
            Page("SCR-MISSION-PREVIEW");
            Set(page, "lbl-mission-title", mission.Title);
            Set(page, "lbl-goal", "Ôn toán tử Python và bảo vệ Nhà chính");
            Set(page, "lbl-waves", "3 đợt");
            Set(page, "lbl-reward-learn", mission.LearningRewardClaimed ? "Đã nhận thưởng học" : "Thưởng khi đạt yêu cầu học");
            Set(page, "lbl-reward-combat", mission.CombatRewardClaimed ? "Đã nhận thưởng trận" : "Thưởng khi thắng trận");
            var units = Empty(page, "list-units");
            units.Add(new Label("Tháp nỏ · Pháo · Băng     |     Tiểu đội cận chiến · Cung · Pháo"));
            Bind(page, "btn-back", () => Run(Missions));
            Bind(page, "btn-start", BeginMission);
        }

        void Countdown(string id, string closesAt, string serverTime)
        {
            var label = Need<Label>(page, id);
            if (closesAt == null)
            {
                label.text = "—";
                return;
            }
            var culture = System.Globalization.CultureInfo.InvariantCulture;
            var remaining = DateTimeOffset.Parse(closesAt, culture) - DateTimeOffset.Parse(serverTime, culture);
            double deadline = Time.realtimeSinceStartupAsDouble + remaining.TotalSeconds;
            void Refresh()
            {
                int seconds = Math.Max(0, (int)Math.Ceiling(deadline - Time.realtimeSinceStartupAsDouble));
                label.text = $"{seconds / 60:00} : {seconds % 60:00}";
                if (seconds == 0 && !Busy && ScreenId == "SCR-CONTEST") Run(Contest);
            }
            Refresh();
            label.schedule.Execute(Refresh).Every(1000);
        }

        async Task Contest()
        {
            var items = await api.GetMissionsAsync(new(), Token);
            var m = items.Items.Single(i => i.Kind == "contest");
            var server = await api.GetAppConfigAsync(new(), Token);
            var board = await api.GetContestBoardAsync(new(m.Contest.ContestId), Token);
            Page("SCR-CONTEST");
            Set(page, "lbl-contest-name", m.Title);
            Set(page, "lbl-contest-state", board.State switch { "open" => "Đang mở", "scheduled" => "Chưa mở", _ => "Đã đóng" });
            Countdown("lbl-time-left", board.State == "open" ? m.Contest.ClosesAt : null, server.ServerTime);
            Set(page, "lbl-my-score", board.Rows.FirstOrDefault(r => r.StudentId == student.Id)?.Score.ToString() ?? "Chưa có điểm");
            int maximum = config.BaseHp * (Result?.Contest != null ? start.BaseHpDisplayMultiplier : config.BaseHpDisplayMultiplier);
            Set(page, "lbl-score-rule", $"10 × đạt ngay + 6 × đạt sau sửa + điểm máu Nhà chính (0–10, tối đa {maximum} máu) + 20 nếu thắng");
            if (Result?.Contest != null)
                Need<Label>(page, "lbl-my-score").text += " · " + HallHealth(Result.Combat.BaseHp);
            var rows = Empty(page, "list-contest-board");
            foreach (var row in board.Rows) rows.Add(new Label($"{row.Rank}. {row.DisplayName} · {row.Score} điểm"));
            Bind(page, "btn-back", () => Run(Island));
            Bind(page, "btn-start-attempt", () => { mission = m; BeginMission(); })
                .SetEnabled(board.State == "open" && (!m.Contest.Scored || m.ActiveAttemptId != null));
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (mock == null) return;
            var dev = Choice(rows, "Dev · Mở contest", () => { mock.OpenContest(); Run(Contest); });
            dev.style.display = DisplayStyle.None;
            Need<Label>(page, "lbl-contest-name").RegisterCallback<ClickEvent>(e =>
            {
                if (e.clickCount >= 3 && board.State == "scheduled") dev.style.display = DisplayStyle.Flex;
            });
#endif
        }

        public void GoHome() => Run(Island);
        public void GoMissions() => Run(Missions);
        public void GoRegion() => Run(Region);
    }
}
