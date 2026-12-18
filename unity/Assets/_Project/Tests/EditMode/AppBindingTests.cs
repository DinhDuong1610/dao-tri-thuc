using DaoTriThuc.Presentation.App;
using NUnit.Framework;
using UnityEditor;
using UnityEngine.UIElements;

namespace DaoTriThuc.Tests.EditMode
{
    public sealed class AppBindingTests
    {
        [Test]
        public void PreviewMatchesEconomy()
        {
            string json = System.IO.File.ReadAllText(System.IO.Path.Combine(
                UnityEngine.Application.dataPath, "../../content/config/economy.json"));
            var config = Newtonsoft.Json.Linq.JObject.Parse(json);
            Assert.AreEqual(GameApp.LearningMaterials, (int)config["firstTimeRewards"]["learning"]);
            Assert.AreEqual(GameApp.CombatMaterials, (int)config["firstTimeRewards"]["combat"]);
            Assert.AreEqual(GameApp.PracticeMaterials, (int)config["practice"]["materialsPerPass"]);
        }

        [TestCase("won", "Chiến thắng!")]
        [TestCase("lost", "Trận này chưa thắng")]
        [TestCase("locked", "Contest đã đóng")]
        [TestCase(null, "Kết quả lượt chơi")]
        public void TitleMatchesOutcome(string outcome, string expected) =>
            Assert.AreEqual(expected, LearningDisplay.ResultTitle(outcome));

        [Test]
        public void PythonPreservesIndentAndSeparatesStringsCommentsAndNumbers()
        {
            string code = LearningDisplay.Python("if x < 3.5:\r\n    print('#1') # return 2");
            StringAssert.Contains("<color=#C792EA>if</color>", code);
            StringAssert.Contains("<color=#F78C6C>3.5</color>", code);
            StringAssert.Contains("\n<color=#8A97B8>2</color>      <color=#E0A8FF>print", code);
            StringAssert.Contains("<color=#C3E88D>'#1'</color>", code);
            StringAssert.EndsWith("<color=#8A97B8># return 2</color>", code);
            StringAssert.DoesNotContain("<size=90>", LearningDisplay.Python("print(\"<size=90>\")"));
            Assert.AreEqual("", LearningDisplay.Python(null));
        }

        [Test]
        public void SettingsRoundTripKeepsMutedLevelAndDisplay()
        {
            string key = "test." + System.Guid.NewGuid();
            try
            {
                var options = PlayerOptions.Load(key);
                Assert.That(options.MusicGain, Is.EqualTo(.75f));
                options.effects = false;
                options.effectsLevel = 37;
                options.reducedMotion = true;
                options.quality = "Low";
                options.width = 1366;
                options.height = 768;
                options.mode = UnityEngine.FullScreenMode.Windowed;
                options.Save(key);
                var read = PlayerOptions.Load(key);
                Assert.That(read.EffectsGain, Is.Zero);
                read.effects = true;
                Assert.That(read.EffectsGain, Is.EqualTo(.37f));
                Assert.That(read.reducedMotion, Is.True);
                Assert.That(read.quality, Is.EqualTo("Low"));
                Assert.That((read.width, read.height, read.mode), Is.EqualTo((1366, 768, UnityEngine.FullScreenMode.Windowed)));
            }
            finally { UnityEngine.PlayerPrefs.DeleteKey(key); }
        }

        [Test]
        public void CreditsIncludeRequiredAndOflFontsOnly()
        {
            var rows = Credit.Read(new[]
            {
                "a,\"A, B\",Author,url,CC BY,,1,0,ready,ui,yes,yes,notes",
                "b,Font,Author,url,SIL OFL 1.1,,1,0,ready,font,no,no,",
                "c,Model,self-made (Blender, file),url,project,,1,0,ready,model,yes,no,notes"
            });
            Assert.That(rows.Length, Is.EqualTo(2));
            Assert.That(rows[0].title, Is.EqualTo("A, B"));
            Assert.That(rows[0].modified, Is.True);
            Assert.That(rows[1].title, Is.EqualTo("Font"));
        }

        [TestCase(1, "gold", "Vàng")]
        [TestCase(2, "silver", "Bạc")]
        [TestCase(3, "bronze", "Đồng")]
        public void ContestBadgeAppearsOnlyAfterFinalization(int rank, string badge, string text)
        {
            var host = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(
                "Assets/_Project/UI/UXML/Components/RankRow.uxml").Instantiate();
            var row = new DaoTriThuc.Application.Ports.ContestRow(rank, "s", "An", "Đảo Sao", 75, badge);
            GameApp.BindContestRow(host, row, false);
            var medal = GameApp.Need<Label>(host, "lbl-rank");
            Assert.That(medal.ClassListContains("c-medal--" + badge), Is.False);
            GameApp.BindContestRow(host, row, true);
            Assert.That(medal.text, Is.EqualTo("Hạng " + rank));
            Assert.That(medal.ClassListContains("c-medal--" + badge), Is.True);
            Assert.That(GameApp.Need<Label>(host, "lbl-island").text, Does.Contain(text));
        }

        [TestCase("INTERNAL", "OVL-RECONNECT")]
        [TestCase("UNAUTHENTICATED", "SCR-LOGIN")]
        [TestCase("WRONG_PHASE", "reload")]
        [TestCase("VERSION_CONFLICT", "reload")]
        [TestCase("QUESTION_NOT_EXPECTED", "reload")]
        [TestCase("SEQ_GAP", "reload")]
        [TestCase("CONFIG_MISMATCH", "update")]
        [TestCase("CLIENT_OUTDATED", "update")]
        [TestCase("CONTEST_CLOSED", "SCR-CONTEST")]
        [TestCase("INVALID_PLACEMENT", "OVL-TOAST")]
        public void ErrorNavigation(string code, string target) => Assert.That(GameApp.Route(code), Is.EqualTo(target));

        [TestCase("SCR-BOOT", "lbl-status btn-retry")]
        [TestCase("SCR-LOGIN", "txt-username txt-password btn-login lbl-error btn-toggle-password lbl-version")]
        [TestCase("OVL-ISLAND-NAME", "txt-island-name lbl-name-error btn-save-name")]
        [TestCase("SCR-REGION", "slot-island-tags list-leaderboard list-activity tab-activity tab-leaderboard btn-open-contest btn-settings btn-back lbl-material lbl-sync-status")]
        [TestCase("SCR-VISIT", "lbl-owner-name lbl-rank lbl-completed list-badges btn-back lbl-visit-banner")]
        [TestCase("SCR-ISLAND", "lbl-island-name lbl-island-level btn-menu-build btn-menu-missions btn-menu-repair btn-menu-contest lbl-repair-badge btn-settings btn-back lbl-material")]
        [TestCase("PNL-BUILD", "list-catalog lbl-preview-status btn-rotate btn-confirm-build btn-cancel-build btn-close lbl-cost lbl-balance-after")]
        [TestCase("PNL-UPGRADE", "lbl-building-name lbl-damage-state lbl-level-current lbl-level-next lbl-cost lbl-effect btn-repair-building btn-upgrade btn-close")]
        [TestCase("PNL-REPAIR", "list-repair-items lbl-repair-summary lbl-repair-total-cost lbl-repair-balance-after btn-repair-all btn-close")]
        [TestCase("SCR-CONTEST", "lbl-contest-name lbl-contest-state lbl-time-left lbl-score-rule lbl-my-score btn-start-attempt lbl-contest-action btn-back list-contest-board")]
        [TestCase("SCR-MISSIONS", "list-missions tab-open tab-done btn-back lbl-empty")]
        [TestCase("SCR-MISSION-PREVIEW", "lbl-mission-title lbl-goal lbl-waves list-units lbl-reward-learn lbl-reward-combat btn-back btn-start")]
        [TestCase("SCR-PVE", "btn-pause btn-resume btn-quit-mission btn-pause-settings panel-pause-menu panel-question lbl-question-text slot-code btn-answer-a btn-answer-b btn-answer-c btn-answer-d txt-short-answer btn-submit-answer btn-continue panel-feedback lbl-feedback-title lbl-feedback-body panel-deploy list-tower-cards list-squad-cards list-owned-squads slot-0 slot-1 slot-2 slot-3 slot-4 btn-rally-a btn-rally-b btn-rally-c btn-start-wave overlay-deploy-pending lbl-deploy-error bar-wave-progress bar-base-hp")]
        [TestCase("SCR-RESULT", "panel-learning panel-combat lbl-learn-first lbl-learn-fixed lbl-learn-missed lbl-combat-outcome lbl-combat-base-hp lbl-combat-reward lbl-learn-reward list-damaged-buildings lbl-damage-total btn-review btn-home lbl-total-granted lbl-waves-cleared lbl-learning-summary")]
        [TestCase("Components/MissionCard", "lbl-title lbl-threshold lbl-deadline lbl-state lbl-reward-learn lbl-reward-combat btn-open")]
        [TestCase("Components/RankRow", "lbl-rank lbl-name lbl-island lbl-score img-online")]
        [TestCase("Components/DamageRow", "lbl-building-name lbl-damage-state lbl-repair-cost")]
        [TestCase("Components/RepairRow", "lbl-building-name lbl-damage-state lbl-repair-effect lbl-repair-cost btn-repair-one")]
        [TestCase("Components/UnitCard", "lbl-unit-name lbl-unit-cost img-portrait")]
        [TestCase("Components/SquadCard", "lbl-squad-name lbl-squad-count lbl-squad-cost img-portrait")]
        [TestCase("Components/SquadStatusRow", "lbl-squad-name lbl-squad-alive lbl-squad-rally")]
        [TestCase("OVL-REWARD", "lbl-reward-amount lbl-reward-title lbl-reward-detail btn-reward-ok")]
        [TestCase("OVL-RECONNECT", "btn-retry-now btn-quit")]
        [TestCase("OVL-CONFIRM", "lbl-confirm-title lbl-confirm-body btn-confirm btn-cancel")]
        [TestCase("OVL-SETTINGS", "tgl-music sld-music tgl-sfx sld-sfx tgl-reduce-motion dd-quality dd-resolution dd-window-mode btn-replay-tutorial btn-credits btn-close btn-logout btn-quit lbl-account")]
        [TestCase("OVL-TUTORIAL", "img-spotlight lbl-step-index lbl-step-title lbl-step-body btn-next btn-skip")]
        [TestCase("OVL-CREDITS", "list-credits btn-close")]
        [TestCase("Components/CreditRow", "lbl-credit-title lbl-credit-author lbl-credit-url lbl-credit-license lbl-credit-modified")]
        [TestCase("OVL-TOAST", "list-toasts")]
        public void TemplateAcceptsSampleData(string screen, string fields)
        {
            var tree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/_Project/UI/UXML/" + screen + ".uxml");
            var scope = tree.Instantiate();
            scope.name = screen;
            foreach (string id in fields.Split(' '))
            {
                var field = GameApp.Need<VisualElement>(scope, id);
                if (id.StartsWith("btn-")) Assert.That(field, Is.InstanceOf<Button>(), id);
                if (id.StartsWith("lbl-")) GameApp.Need<Label>(scope, id).text = "Đảo Sao · 12 vật liệu";
                if (id.StartsWith("txt-")) GameApp.Need<TextField>(scope, id).value = "Đảo Sao";
            }
        }
    }
}
