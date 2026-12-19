using System;
using System.Linq;
using System.Threading.Tasks;
using DaoTriThuc.Application.Ports;
using UnityEngine;
using UnityEngine.UIElements;

namespace DaoTriThuc.Presentation.App
{
    public sealed partial class GameApp
    {
        void Countdown(string id, string closesAt, string serverTime, Action expired = null)
        {
            var label = Need<Label>(page, id);
            if (closesAt == null)
            {
                label.text = "—";
                return;
            }
            double origin = Time.realtimeSinceStartupAsDouble;
            void Refresh()
            {
                int seconds = ContestView.Remaining(closesAt, serverTime, Time.realtimeSinceStartupAsDouble - origin);
                label.text = $"{seconds / 60:00} : {seconds % 60:00}";
                if (seconds == 0) expired?.Invoke();
                else label.schedule.Execute(Refresh).StartingIn(1000);
            }
            Refresh();
        }

        const string ContestIslandHint = "Trận contest diễn ra trên đảo của em — không bị hư công trình";

        Task Contest() => LoadContest(null);

        async Task RefreshClosedContest()
        {
            state = await api.GetAttemptStateAsync(new(start.AttemptId), Token);
            if (state.State == "locked") LockedContestResult();
            else
            {
                await LoadContest(mission.Contest.ContestId);
                Toast("Contest đã đóng. Kết quả đã lưu đến câu cuối cùng em nộp.");
            }
        }

        Task LoadContest(string id) => WithLoading("SCR-CONTEST", "Đang tải contest…", () => LoadContestData(id));

        async Task LoadContestData(string id)
        {
            var items = await api.GetMissionsAsync(new(), Token);
            var item = items.Items.Where(i => i.Contest != null && (id == null || i.Contest.ContestId == id))
                .OrderBy(i => i.Contest.State switch
                {
                    "open" => 0, "closed" => 1, "scheduled" => 2, _ => i.Contest.MakeupAvailable ? 3 : 4
                }).FirstOrDefault();
            var contest = item?.Contest;
            var board = contest == null ? null : await api.GetContestBoardAsync(new(contest.ContestId), Token);
            string closesAt = board?.State == "open" ? contest.ClosesAt : null;
            string now = closesAt == null ? null : (await api.GetAppConfigAsync(new(), Token)).ServerTime;
            var model = new ContestView(item, board, student.Id, ContestView.Remaining(closesAt, now, 0));
            var offset = ScreenId == "SCR-CONTEST" ? Need<ScrollView>(page, "list-contest-board").scrollOffset : Vector2.zero;
            Page("SCR-CONTEST");
            Set(page, "lbl-contest-name", item?.Title ?? "Contest của lớp");
            bool scheduled = board?.State == "scheduled";
            string opensAt = null; // MissionContest only supplies ClosesAt today.
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            opensAt = mock?.DemoOpensAt;
#endif
            Set(page, "lbl-contest-state", scheduled ? ContestView.OpeningTime(opensAt, TimeZoneInfo.Local) : model.State);
            Need<Label>(page, "lbl-contest-state").EnableInClassList("contest-neutral", !model.CanPlay);
            page.Q(className: "scr-contest__timer-box").style.display =
                closesAt == null ? DisplayStyle.None : DisplayStyle.Flex;
            Set(page, "lbl-my-score", model.Detail);
            if (contest != null && !contest.MakeupAvailable)
            {
                var hint = new Label(ContestIslandHint) { style = { whiteSpace = WhiteSpace.Normal } };
                hint.AddToClassList("t-caption");
                Need<Label>(page, "lbl-my-score").parent.Add(hint);
            }
            Bind(page, "btn-back", () => Run(Island));
            var play = Bind(page, "btn-start-attempt", () => Preview(item));
            string reason = board?.State switch
            {
                "scheduled" => "CHƯA ĐẾN GIỜ MỞ",
                "finalized" => "CONTEST ĐÃ ĐÓNG",
                "open" when contest.Scored => "EM ĐÃ NỘP LƯỢT",
                null => "CHƯA CÓ CONTEST",
                _ => "ĐANG CHỐT ĐIỂM"
            };
            Set(page, "lbl-contest-action", model.Action ?? reason);
            play.SetEnabled(model.CanPlay);
            play.Q(className: "ic-play").style.display = model.CanPlay ? DisplayStyle.Flex : DisplayStyle.None;
            Countdown("lbl-time-left", closesAt, now, () =>
            {
                play.SetEnabled(false);
                Set(page, "lbl-contest-action", "ĐANG CHỐT ĐIỂM");
                Set(page, "lbl-contest-state", "Đang chốt contest…");
            });

            var rows = Empty(page, "list-contest-board");
            if (board == null || board.Rows.Count == 0)
            {
                var empty = new Label(board == null ? "Thầy cô chưa giao contest nào." :
                    scheduled ? "Khi các bạn nộp bài, điểm sẽ hiện ở đây." :
                    model.CanPlay && board.State == "open" ? "Chưa ai ghi điểm. Em thử sức đầu tiên nhé!" :
                    "Contest này chưa có lượt tính điểm.");
                empty.AddToClassList("contest-empty");
                empty.AddToClassList("t-body");
                rows.Add(empty);
            }
            if (board != null)
            {
                foreach (var row in board.Rows)
                    BindContestRow(Component(rows, "RankRow"), row, board.State == "finalized");
                var scroll = (ScrollView)rows;
                scroll.schedule.Execute(() => scroll.scrollOffset = offset);
            }
            if (board?.State != "finalized" || contest.State != "finalized")
            {
                page.schedule.Execute(() =>
                {
                    if (!Busy && overlay == null) _ = Execute(() => LoadContest(id), polling: true);
                }).StartingIn(4000);
            }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (mock != null && board?.State == "scheduled")
            {
                Need<Label>(page, "lbl-contest-name").RegisterCallback<ClickEvent>(e =>
                {
                    if (e.clickCount == 3) { mock.OpenContest(demoPeers: true); Run(Contest); }
                });
            }
#endif
        }

        public static void BindContestRow(VisualElement host, ContestRow row, bool finalized)
        {
            string badge = finalized ? row.Badge : null;
            var rank = Need<Label>(host, "lbl-rank");
            rank.text = "Hạng " + row.Rank;
            foreach (string tier in new[] { "gold", "silver", "bronze" })
                rank.EnableInClassList("c-medal--" + tier, badge == tier);
            string medal = ContestView.Medal(badge);
            Set(host, "lbl-name", Short(row.DisplayName, 20));
            Set(host, "lbl-island", (medal == "" ? "" : "Huy hiệu " + medal + " · ") + Short(row.IslandName ?? "Chưa đặt tên", 20));
            Set(host, "lbl-score", row.Score + " điểm");
            Show(host, "img-online", false);
        }
    }
}
