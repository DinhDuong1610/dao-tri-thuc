using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using DaoTriThuc.Application.Ports;
using DaoTriThuc.Infrastructure.Mock;
using DaoTriThuc.Presentation.App;
using NUnit.Framework;

namespace DaoTriThuc.Tests.EditMode
{
    public sealed class ContestViewTests
    {
        [TestCase("scheduled", false, false, false, 0, "Sắp mở", null)]
        [TestCase("open", false, false, false, 1, "Đang mở", "BẮT ĐẦU LƯỢT")]
        [TestCase("open", true, true, false, 1, "Đang mở", "TIẾP TỤC")]
        [TestCase("open", true, false, false, 1, "Đã nộp · Chờ đóng", null)]
        [TestCase("open", false, false, false, 0, "Đang chốt contest…", null)]
        [TestCase("closed", false, false, false, 0, "Đang chốt contest…", null)]
        [TestCase("finalized", true, false, false, 0, "Đã đóng · Đã chốt", null)]
        [TestCase("finalized", false, false, true, 0, "Đã đóng · Đã chốt", "LÀM BÙ")]
        [TestCase("finalized", false, true, false, 0, "Đã đóng · Đã chốt", "TIẾP TỤC LÀM BÙ")]
        public void ServerStateControlsAction(string state, bool scored, bool active, bool makeup,
            int seconds, string title, string action)
        {
            var contest = new MissionContest("c", state, null, scored, makeup);
            var item = new MissionItem("a", "contest", "Python", null, false, false,
                active ? "attempt" : null, false, 0, contest);
            var board = new GetContestBoardResponse(state, new[] { new ContestRow(3, "me", "An", null, 65, null) });
            var model = new ContestView(item, board, "me", seconds);
            Assert.That(model.State, Is.EqualTo(title));
            Assert.That(model.Action, Is.EqualTo(action));
            Assert.That(model.CanPlay, Is.EqualTo(action != null));
            if (scored && !active) Assert.That(model.Detail, Does.Contain("65 điểm · Hạng 3"));
            if (makeup) Assert.That(model.Detail, Does.Contain("không tính xếp hạng"));
        }

        [Test]
        public void EmptyClassHasNoAction()
        {
            var model = new ContestView(null, null, "me", 0);
            Assert.That(model.State, Is.EqualTo("Chưa có contest"));
            Assert.That(model.CanPlay, Is.False);
        }

        [TestCase("2031-01-01T07:03:00Z", "Mở lúc 14:03")]
        [TestCase("2031-01-01T20:05:00+02:00", "Mở lúc 01:05")]
        [TestCase(null, "Chờ thầy cô mở")]
        [TestCase("invalid", "Chờ thầy cô mở")]
        public void OpeningUsesLocalTime(string instant, string expected)
        {
            var zone = TimeZoneInfo.CreateCustomTimeZone("Test", TimeSpan.FromHours(7), "Test", "Test");
            Assert.That(ContestView.OpeningTime(instant, zone), Is.EqualTo(expected));
        }

        [TestCase(0, 61)]
        [TestCase(1.2, 60)]
        [TestCase(100, 0)]
        public void CountdownUsesOnlyServerAndElapsedTime(double elapsed, int seconds) =>
            Assert.That(ContestView.Remaining("2031-01-01T07:01:01+07:00", "2031-01-01T00:00:00Z", elapsed),
                Is.EqualTo(seconds));

        [TestCase("gold", "Vàng")]
        [TestCase("silver", "Bạc")]
        [TestCase("bronze", "Đồng")]
        [TestCase(null, "")]
        public void BadgeText(string tier, string label) => Assert.That(ContestView.Medal(tier), Is.EqualTo(label));

        [Test]
        public async Task MockBoardKeepsTiesAndDefersBadges()
        {
            var root = Path.GetFullPath("../content");
            var mock = new FullMockBackend(root) { HideContest = true };
            IBackendClient api = mock;
            var empty = await api.GetMissionsAsync(new(), default);
            Assert.That(empty.Items.Any(i => i.Contest != null), Is.False);
            mock.HideContest = false;
            mock.OpenContest(demoPeers: true);
            var item = (await api.GetMissionsAsync(new(), default)).Items.Single(i => i.Contest != null);
            var request = new GetContestBoardRequest(item.Contest.ContestId);
            var open = await api.GetContestBoardAsync(request, default);
            Assert.That(open.State, Is.EqualTo("open"));
            mock.AwaitingContestFinalization = true;
            mock.CloseContest();
            var closed = await api.GetContestBoardAsync(request, default);
            Assert.That(closed.State, Is.EqualTo("closed"));
            Assert.That(closed.Rows.All(r => r.Badge == null), Is.True);
            mock.AwaitingContestFinalization = false;
            var final = await api.GetContestBoardAsync(request, default);
            Assert.That(final.State, Is.EqualTo("finalized"));
            Assert.That(final.Rows.Select(r => r.Rank), Is.EqualTo(new[] { 1, 1, 3 }));
            Assert.That(final.Rows.Select(r => r.Badge), Is.EqualTo(new[] { "gold", "gold", "bronze" }));
        }
    }
}
