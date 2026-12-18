#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DaoTriThuc.Application.Ports;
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
        void BeginCapture()
        {
            var args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "-captureFlow");
            if (index < 0) return;
            UnityEngine.Application.runInBackground = true;
            capturePath = args[index + 1];
            StartCoroutine(PlayThrough(true));
        }

        IEnumerator Frame(string id)
        {
            if (capturePath == null) yield break;
            yield return null;
            yield return null;
            yield return new WaitForEndOfFrame();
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

        public bool Recovered { get; private set; }
        public string RepairedId { get; private set; }
        public int BeforeRepair { get; private set; }
        public int RepairFee { get; private set; }

        void Expect(string id)
        {
            if (Busy || Ui?.name != id)
                throw new InvalidOperationException($"Expected {id}, got {Ui?.name} (busy={Busy})");
        }

        // Drive the same presenters as the buttons. Leave the first wave undefended to exercise repair.
        public IEnumerator PlayThrough(bool interrupt)
        {
            yield return new WaitUntil(() => !Busy && ScreenId == "SCR-LOGIN");
            Latency = 0;
            yield return Frame("Login");
            SignIn("demo", "1234");
            Expect("OVL-ISLAND-NAME");
            Rename("Đảo Sao");
            Expect("SCR-REGION");
            yield return Frame("Region");
            GoHome();
            Expect("SCR-ISLAND");
            yield return Frame("Island");
            GoMissions();
            Expect("SCR-MISSIONS");
            yield return Frame("Missions");
            Preview();
            Expect("SCR-MISSION-PREVIEW");
            BeginMission();
            Expect("SCR-PVE");
            yield return Frame("Question");
            string[] answers = { "6", "5", "5", "4.0", "3", "1", "8", "14" };
            for (int step = 0; step < 24 && Result == null; step++)
            {
                if (state.PendingQuestion is PendingQuestion q)
                {
                    Submit(q.Kind switch
                    {
                        "singleChoice" => new Answer(OptionId: "a"),
                        "trueFalse" => new Answer(Value: true),
                        _ => new Answer(Text: answers[state.Results.Count])
                    });
                    if (!Feedback) throw new InvalidOperationException("Missing feedback");
                    Recover();
                }
                else if (state.Phase == "deploying")
                {
                    yield return Frame("Deploy");
                    Launch();
                    if (runner == null) throw new InvalidOperationException("Missing confirmed wave");
                    Pause(true);
                    long beforePause = Tick;
                    yield return null;
                    if (Tick != beforePause) throw new InvalidOperationException("Wave advanced while paused");
                    Pause(false);
                    yield return new WaitUntil(() => Tick >= 120);
                    yield return Frame("Battle");
                    if (interrupt && !Recovered)
                    {
                        string id = state.AttemptId;
                        int wave = state.CurrentWave;
                        FailNext();
                        Recover();
                        if (OverlayId != "OVL-RECONNECT") throw new InvalidOperationException("Reconnect expected");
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
            Reward();
            Expect("OVL-REWARD");
            GoHome();
            Repairs();
            Expect("PNL-REPAIR");
            yield return Frame("Repair");
            var damaged = home.Buildings.First(b => b.RepairCost > 0);
            RepairedId = damaged.Id;
            RepairFee = damaged.RepairCost;
            BeforeRepair = home.Balance.Value;
            RepairOne(RepairedId);
            if (home.Balance != BeforeRepair - RepairFee || home.Buildings.Single(b => b.Id == RepairedId).Status != "intact"
                || (interrupt && !Recovered)) throw new InvalidOperationException("Flow validation failed");
            if (capturePath != null) UnityEngine.Application.Quit(0);
        }
    }
}
#endif
