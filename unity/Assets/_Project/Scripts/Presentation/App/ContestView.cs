using System;
using System.Globalization;
using System.Linq;
using DaoTriThuc.Application.Ports;

namespace DaoTriThuc.Presentation.App
{
    public sealed class ContestView
    {
        public const string Formula = "10 × đạt ngay + 6 × đạt sau sửa + máu Nhà chính (0–10) + 20 nếu thắng";
        public const string Makeup = "Làm bù — không tính xếp hạng contest";
        public string State { get; }
        public string Detail { get; }
        public string Action { get; }
        public bool CanPlay => Action != null;

        public ContestView(MissionItem item, GetContestBoardResponse board, string studentId, int seconds)
        {
            var contest = item?.Contest;
            if (contest == null)
            {
                State = "Chưa có contest";
                Detail = "Thầy cô chưa giao contest nào.";
                return;
            }
            var me = board.Rows.FirstOrDefault(row => row.StudentId == studentId);
            string score = me == null ? "Chưa có điểm" : $"{me.Score} điểm · Hạng {me.Rank}";
            bool active = item.ActiveAttemptId != null;
            switch (board.State)
            {
                case "scheduled":
                    State = "Sắp mở";
                    Detail = "Chưa mở — thầy cô sẽ mở trên lớp";
                    break;
                case "open" when seconds > 0:
                    if (contest.Scored && !active)
                    {
                        State = "Đã nộp · Chờ đóng";
                        Detail = "Em đã nộp lượt contest · " + score;
                    }
                    else
                    {
                        State = "Đang mở";
                        Detail = active ? "Đang làm · " + score : "Chưa nộp lượt · 1 lượt tính điểm";
                        Action = active ? "TIẾP TỤC" : "BẮT ĐẦU LƯỢT";
                    }
                    break;
                case "finalized":
                    State = "Đã đóng · Đã chốt";
                    Detail = score;
                    if (!contest.Scored && (contest.MakeupAvailable || active))
                    {
                        Detail = Makeup;
                        Action = active ? "TIẾP TỤC LÀM BÙ" : "LÀM BÙ";
                    }
                    break;
                default:
                    State = "Đang chốt contest…";
                    Detail = score;
                    break;
            }
        }

        public static string OpeningTime(string opensAt, TimeZoneInfo zone)
        {
            if (!DateTimeOffset.TryParse(opensAt, CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal, out var instant)) return "Chờ thầy cô mở";
            return "Mở lúc " + TimeZoneInfo.ConvertTime(instant, zone).ToString("HH:mm", CultureInfo.InvariantCulture);
        }

        public static int Remaining(string closesAt, string serverTime, double elapsed)
        {
            if (closesAt == null) return 0;
            var culture = CultureInfo.InvariantCulture;
            var duration = DateTimeOffset.Parse(closesAt, culture) - DateTimeOffset.Parse(serverTime, culture);
            return Math.Max(0, (int)Math.Ceiling(duration.TotalSeconds - elapsed));
        }

        public static string Medal(string badge) => badge switch
        {
            "gold" => "Vàng", "silver" => "Bạc", "bronze" => "Đồng", _ => ""
        };
    }
}
