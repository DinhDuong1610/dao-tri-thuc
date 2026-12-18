#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine;
using UnityEngine.UIElements;

namespace DaoTriThuc.Presentation.App
{
    public sealed partial class GameApp
    {
        string preferenceScope = "dtt.";
        string AccountKey(string feature) => preferenceScope + feature + "." + student.Id;
        bool Seen(string feature) => PlayerPrefs.GetInt(AccountKey(feature)) == 1;
        void Remember(string feature)
        {
            PlayerPrefs.SetInt(AccountKey(feature), 1);
            PlayerPrefs.Save();
        }

        string replayOrigin;
        int tutorialStep;

        void Replay()
        {
            string origin = ScreenId;
            Run(async () =>
            {
                await Region();
                replayOrigin = origin;
                Teach(1);
            });
        }

        void FinishTutorial(bool skipped)
        {
            string origin = replayOrigin;
            replayOrigin = null;
            tutorialStep = 0;
            Close();
            if (origin == null) Remember("tutorial");
            else if (origin != ScreenId)
            {
                if (origin == "SCR-ISLAND") RenderHome();
                else GoRegion();
            }
            if (skipped && origin == null) Toast(vi["tutorial.toast.skipped"]);
        }

        void AdvanceTutorial()
        {
            if (tutorialStep == 5) { FinishTutorial(false); return; }
            if (tutorialStep == 1) RenderHome();
            Teach(tutorialStep + 1);
        }

        void Teach(int step)
        {
            tutorialStep = step;
            var dialog = Open("OVL-TUTORIAL");
            Set(dialog, "lbl-step-index", vi["tutorial.step.index"].Replace("{current}", step.ToString()).Replace("{total}", "5"));
            Set(dialog, "lbl-step-title", vi[$"tutorial.step{step}.title"]);
            Set(dialog, "lbl-step-body", vi[$"tutorial.step{step}.body"]);
            Bind(dialog, "btn-skip", () => FinishTutorial(true));
            var next = Bind(dialog, "btn-next", AdvanceTutorial);
            next.Q<Label>().text = vi[step == 5 ? "tutorial.btn-finish.label" : "tutorial.btn-next.label"];
            dialog.schedule.Execute(next.Focus);
            Spotlight(dialog, step);
        }

        void Spotlight(VisualElement dialog, int step)
        {
            var host = Need<VisualElement>(dialog, "root-ovl-tutorial");
            var ring = Need<VisualElement>(host, "img-spotlight");
            var target = step switch
            {
                1 => page.Q("my-island") ?? Need<VisualElement>(page, "slot-island-tags"),
                2 => page.Q(className: "scr-island__profile"),
                3 => Need<Button>(page, "btn-menu-missions"),
                4 => page.Q("town-hall-tag"),
                _ => Need<Button>(page, "btn-menu-build")
            };
            host.style.backgroundColor = Color.clear;
            host.style.justifyContent = step is 1 or 3 or 5 ? Justify.FlexStart : Justify.FlexEnd;
            if (step == 4) host.style.alignItems = Align.FlexStart;
            var shades = new VisualElement[4];
            for (int i = 0; i < shades.Length; i++)
            {
                var shade = shades[i] = new VisualElement { pickingMode = PickingMode.Ignore };
                shade.style.position = Position.Absolute;
                shade.style.backgroundColor = new Color(.01f, .06f, .12f, .68f);
                host.Insert(0, shade);
            }
            VisualElement material = null;
            if (step == 5)
            {
                material = new VisualElement { pickingMode = PickingMode.Ignore };
                material.AddToClassList("ovl-tutorial__spotlight");
                host.Add(material);
                host.style.justifyContent = Justify.Center;
            }
            static void Place(VisualElement e, float x, float y, float w, float h)
            {
                e.style.left = x;
                e.style.top = y;
                e.style.width = Mathf.Max(0, w);
                e.style.height = Mathf.Max(0, h);
            }
            void Layout()
            {
                float w = host.layout.width, h = host.layout.height;
                if (!(w > 0 && h > 0)) return;
                var r = target == null ? new Rect(w / 2 - 60, h / 2 - 40, 120, 80) :
                    host.WorldToLocal(target.worldBound);
                if (float.IsNaN(r.x)) return;
                if (step == 4)
                {
                    r = new Rect(r.center.x - 80, r.center.y - 75, 160, 150);
                    host.style.alignItems = r.center.x < w / 2 ? Align.FlexEnd : Align.FlexStart;
                }
                if (step == 1)
                    host.style.alignItems = r.center.x < w / 2 ? Align.FlexEnd : Align.FlexStart;
                float x = Mathf.Max(0, r.xMin - 6), y = Mathf.Max(0, r.yMin - 6);
                float right = Mathf.Min(w, r.xMax + 6), bottom = Mathf.Min(h, r.yMax + 6);
                Place(ring, x, y, right - x, bottom - y);
                Place(shades[0], 0, 0, w, y);
                Place(shades[1], 0, bottom, w, h - bottom);
                Place(shades[2], 0, y, x, bottom - y);
                Place(shades[3], right, y, w - right, bottom - y);
                if (material != null)
                {
                    var chip = host.WorldToLocal(Need<VisualElement>(page, "chip-material").worldBound);
                    Place(material, chip.x - 3, chip.y - 3, chip.width + 6, chip.height + 6);
                }
            }
            host.RegisterCallback<GeometryChangedEvent>(_ => Layout());
            host.schedule.Execute(Layout).Every(50);
        }
    }
}
#endif
