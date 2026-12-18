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
        void LockedContestResult()
        {
            Page("SCR-RESULT");
            page.Q<Label>(className: "scr-result__subtitle").text = mission.Title;
            Need<VisualElement>(page, "panel-learning").Q<Label>(className: "c-badge--ready").text =
                state.Learning.Passed ? "Đạt yêu cầu" : "Đã lưu";
            Need<VisualElement>(page, "panel-combat").Q<Label>(className: "c-badge--ready").text = "Đã đóng";
            string Count(string outcome) => state.Results.Count(x => x.Outcome == outcome) + " yêu cầu";
            Set(page, "lbl-learn-first", Count("first_try"));
            Set(page, "lbl-learn-fixed", Count("after_retry"));
            Set(page, "lbl-learn-missed", Count("not_met"));
            Set(page, "lbl-learning-summary", $"Đã đạt {state.Learning.Met}/{start.RequirementCount} yêu cầu");
            Set(page, "lbl-combat-outcome", "Contest đã đóng");
            Set(page, "lbl-combat-base-hp", HallHealth(state.BaseHp) + $" → {state.BaseHp * 10 / config.BaseHp} điểm");
            Set(page, "lbl-waves-cleared", $"Đã lưu {state.Waves.Count}/{start.WaveCount} đợt");
            Set(page, "lbl-no-loss-note", ContestView.Formula);
            Need<Label>(page, "lbl-no-loss-note").style.whiteSpace = WhiteSpace.Normal;
            foreach (string id in new[] { "lbl-learn-reward", "lbl-combat-reward", "lbl-total-granted", "panel-damage" })
                Show(page, id, false);
            page.Q<Label>(className: "scr-result__btn-review-label").text = "BẢNG CONTEST";
            Bind(page, "btn-review", () => Run(() => LoadContest(mission.Contest.ContestId)));
            Bind(page, "btn-home", GoHome);
            Toast("Contest đã đóng. Kết quả đã lưu đến câu cuối cùng em nộp.");
        }

        void Results()
        {
            Page("SCR-RESULT");
            var learn = Result.Learning;
            var battle = Result.Combat;
            page.Q<Label>(className: "scr-result__subtitle").text = mission.Title;
            Need<VisualElement>(page, "panel-learning").Q<Label>(className: "c-badge--ready").text =
                learn.Passed ? "Đạt yêu cầu" : "Cần ôn thêm";
            Need<VisualElement>(page, "panel-combat").Q<Label>(className: "c-badge--ready").text =
                battle.Outcome == "won" ? "Chiến thắng" : "Chưa thắng";
            string Count(string outcome) => learn.Results.Count(x => x.Outcome == outcome) + " yêu cầu";
            Set(page, "lbl-learn-first", Count("first_try"));
            Set(page, "lbl-learn-fixed", Count("after_retry"));
            Set(page, "lbl-learn-missed", Count("not_met"));
            int combat = Result.Rewards.Where(x => x.Kind == "combat_first").Sum(x => x.Amount);
            int total = Result.Rewards.Sum(x => x.Amount);
            Set(page, "lbl-learning-summary", $"Đạt {learn.Met}/{learn.Results.Count} yêu cầu");
            int cleared = state.Waves.Count - (battle.Outcome == "lost" ? 1 : 0);
            Set(page, "lbl-waves-cleared", $"Vượt qua {cleared}/{start.WaveCount} đợt");
            Set(page, "lbl-total-granted", $"Tổng nhận lượt này +{total} vật liệu");
            page.Q<Label>(className: "scr-result__btn-review-label").text = "XEM YÊU CẦU";
            Set(page, "lbl-learn-reward", $"Thưởng học +{total - combat} vật liệu");
            Set(page, "lbl-combat-outcome", battle.Outcome == "won" ? "Đã bảo vệ Nhà chính" : "Nhà chính đã thất thủ");
            Set(page, "lbl-combat-base-hp", HallHealth(battle.BaseHp));
            Set(page, "lbl-combat-reward", $"Thưởng trận +{combat} vật liệu");
            Show(page, "lbl-no-loss-note", battle.Outcome == "lost" || Result.Contest != null);
            if (Result.Contest != null)
            {
                Set(page, "lbl-combat-base-hp", HallHealth(battle.BaseHp) + $" → {battle.BaseHp * 10 / config.BaseHp} điểm");
                Set(page, "lbl-no-loss-note", ContestView.Formula);
                Need<Label>(page, "lbl-no-loss-note").style.whiteSpace = WhiteSpace.Normal;
            }
            Set(page, "lbl-repair-cap", $"Trần mỗi lượt {config.Repair.MaxPerAttempt} vật liệu");
            Show(page, "lbl-damage-lead", Result.Repair.Count > 0);
            Show(page, "lbl-damage-empty", Result.Repair.Count == 0);
            var list = Empty(page, "list-damaged-buildings");
            foreach (var quote in Result.Repair)
            {
                var b = home.Buildings.First(x => x.Id == quote.BuildingId);
                var row = Component(list, "DamageRow");
                Set(row, "lbl-building-name", $"{Title(b.Type)} · Cấp {b.Level}");
                Set(row, "lbl-damage-state", vi["repair.state." + quote.Status]);
                Set(row, "lbl-repair-cost", quote.Cost + " vật liệu");
            }
            Set(page, "lbl-damage-total", $"Tổng phí sửa {Result.Repair.Sum(x => x.Cost)} vật liệu");
            Bind(page, "btn-review", () => Toast(string.Join("\n", learn.Results.Select(x =>
                x.Title + (x.Outcome == "not_met" ? " · Cần ôn" : " · Đã đạt")))));
            Bind(page, "btn-home", Reward);
        }

        public void Reward()
        {
            var dialog = Open("OVL-REWARD");
            if (Result.Rewards.Sum(x => x.Amount) > 0) Cue("SFX-REWARD");
            Set(dialog, "lbl-reward-amount", $"+{Result.Rewards.Sum(x => x.Amount)} vật liệu");
            Set(dialog, "lbl-reward-title", Result.Contest == null ? "Thưởng thực nhận" :
                $"{Result.Contest.Score} điểm · Hạng tạm thời {Result.Contest.ProvisionalRank}");
            Set(dialog, "lbl-reward-detail", $"Trong kho có {Result.Balance} vật liệu");
            Bind(dialog, "btn-reward-ok", () => { if (Result.Contest != null) Run(() => LoadContest(mission.Contest.ContestId)); else GoHome(); });
        }
    }
}
