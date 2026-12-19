using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DaoTriThuc.Domain.Combat.Core;
using DaoTriThuc.Presentation.Fx;
using UnityEngine;
using UnityEngine.UIElements;
using Button = UnityEngine.UIElements.Button;

namespace DaoTriThuc.Presentation.Combat
{
    public sealed class CombatPlayground : MonoBehaviour
    {
        [HideInInspector] public string ConfigJson, Vectors;
        public Camera ViewCamera;
        public Vector3 Focus, Offset;
        public Vector3[] Feet;
        public GameObject[] Landings;
        public MeshCollider Beach;
        public Mesh WallTile, OpenGate;
        public Material Masonry;
        public GameObject[] Prefabs;
        public FxCatalog Fx;
        public Material Bars;
        public CrowdModel[] Models;
        [Min(0)] public int CorrectAnswers = 3;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private CombatConfig config;
        private CombatRunner runner;
        private CombatState previous;
        private CombatView view;
        private readonly List<DeployCommand> commands = new();
        private readonly List<(Button button, Vector3 point)> markers = new();
        private VisualElement root, panel;
        private Label status, message;
        private int slot = 1, rally = 1, squad = 1;
        private bool running, fast;
        private CameraRig rig;
        private string output, expected;
        private long ticks;
        private bool shot, measure;
        private readonly List<float> samples = new(16000);
        private int peak;
        private (int wave, int hp, int balance, int count, bool fast) lastHud;
        private CombatState State => runner.State;
        private int Wave => State.WaveIndex;

        private void Start()
        {
            config = CombatConfig.Parse(ConfigJson);
            root = GetComponent<UIDocument>().rootVisualElement;
            root.style.unityFontStyleAndWeight = FontStyle.Bold;
            root.style.fontSize = 16;
            root.style.color = Color.white;
            var hud = Row(root);
            status = new Label();
            status.style.unityTextAlign = TextAnchor.MiddleLeft;
            status.style.minWidth = 420;
            hud.Add(status);
            Add(hud, "1× / 2×", () => runner.DoubleSpeed = fast = !fast);
            rig = CameraRig.Attach(ViewCamera);
            rig.Root = root;
            var grid = config.StandardLayout.Grid;
            var size = new Vector3(grid.WidthMm, 0, grid.HeightMm) * .001f;
            rig.Focus(new Bounds(size / 2, size + new Vector3(2, 0, 3)));
            Add(hud, "↶", () => rig.Rotate(-10));
            Add(hud, "↷", () => rig.Rotate(10));
            Add(hud, "−", () => rig.Zoom(ViewCamera.pixelRect.center, 1.12f));
            Add(hud, "+", () => rig.Zoom(ViewCamera.pixelRect.center, .88f));
            Add(hud, "Về giữa", rig.ResetView);
            message = new Label();
            message.style.color = new Color(1, .86f, .45f);
            hud.Add(message);
            panel = new VisualElement();
            panel.style.position = Position.Absolute;
            panel.style.bottom = 10;
            panel.style.alignSelf = Align.Center;
            root.Add(panel);
            var args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, "-combatOutput");
            if (at >= 0)
            {
                output = args[at + 1];
                measure = args.Contains("-combatMeasure");
                Directory.CreateDirectory(output);
                QualitySettings.SetQualityLevel(Array.IndexOf(QualitySettings.names, "High"), true);
                QualitySettings.vSyncCount = 0;
                UnityEngine.Application.targetFrameRate = -1;
                hud.SetEnabled(false);
                rig.ResetView();
                Replay(measure ? 3 : 1);
            }
            else Deploy(null);
            if (Fx.TryGet("BGM-BATTLE", out var music) && music.Clips.Length > 0)
            {
                var source = gameObject.AddComponent<AudioSource>();
                source.clip = music.Clips[0];
                source.volume = music.Volume;
                source.loop = true;
                source.Play();
            }
        }

        private static VisualElement Row(VisualElement parent)
        {
            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            row.style.alignItems = Align.Center;
            row.style.backgroundColor = new Color(.025f, .105f, .19f, .94f);
            row.style.paddingLeft = row.style.paddingRight = 10;
            row.style.paddingTop = row.style.paddingBottom = 4;
            parent.Add(row);
            return row;
        }

        private static Button Add(VisualElement parent, string title, Action action)
        {
            var button = new Button(action) { text = title };
            button.style.height = 34;
            button.style.color = Color.white;
            button.style.backgroundColor = new Color(.07f, .36f, .43f);
            button.style.paddingLeft = button.style.paddingRight = 10;
            parent.Add(button);
            return button;
        }

        private void Bind(CombatState state)
        {
            view?.Dispose();
            runner = new CombatRunner(state) { DoubleSpeed = fast };
            view = new CombatView(this, runner);
        }

        private void Deploy(CombatState last)
        {
            previous = last;
            commands.Clear();
            running = false;
            message.text = last == null ? "" : "Đã giữ đảo • +" + Grant + " tiếp viện";
            Bind(Preview());
            squad = State.Squads.FirstOrDefault()?.SquadId ?? 1;
            Controls();
        }

        private int Grant => CorrectAnswers * config.Reinforcement.PerRequirementMet;
        private CombatState Preview() => previous == null
            ? new CombatState(config, config.StandardLayout, 745, commands, 1,
                new CombatAttemptOptions(config.Reinforcement.Initial + Grant))
            : previous.StartNextWave(commands, Grant);

        private void Submit(DeployCommand command)
        {
            commands.Add(command);
            CombatState next;
            try { next = Preview(); }
            catch (CombatDeploymentException ex)
            {
                commands.RemoveAt(commands.Count - 1);
                message.text = ex.Code switch
                {
                    "insufficient_reinforcement" => "Không đủ tiếp viện",
                    "tower_level_limit" => "Tháp đã đạt cấp tối đa",
                    "occupied_slot" => "Bệ đã có tháp",
                    "missing_tower" => "Hãy đặt tháp trước",
                    "squad_limit" => "Đã đủ tiểu đội",
                    "unknown_squad" or "invalid_squad_id" => "Hãy chọn tiểu đội còn quân",
                    "unknown_slot" => "Bệ không hợp lệ",
                    "unknown_tower_type" => "Loại tháp không hợp lệ",
                    "unknown_squad_type" => "Loại đội không hợp lệ",
                    "unknown_rally_point" => "Điểm tập kết không hợp lệ",
                    _ => "Lệnh không hợp lệ"
                };
                view.Effect("SFX-UI-ERROR", Focus);
                return;
            }
            Bind(next);
            if (command is DeployCommand.BuySquad buy) squad = buy.SquadId;
            message.text = "";
            Controls();
        }

        private void Clear()
        {
            foreach (var marker in markers) marker.button.RemoveFromHierarchy();
            markers.Clear();
            panel.Clear();
        }

        private void Marker(string title, Vector3 point, bool selected, Action choose)
        {
            var button = Add(root, title, choose);
            button.style.position = Position.Absolute;
            if (selected) button.style.backgroundColor = new Color(.83f, .35f, .06f);
            markers.Add((button, point));
        }

        private void Controls()
        {
            Clear();
            foreach (var pad in State.Layout.Slots)
                Marker("B" + pad.Id, Feet[pad.Id - 1], slot == pad.Id, () => { slot = pad.Id; Controls(); });
            foreach (var flag in State.Layout.RallyPoints)
                Marker("T" + flag.Id, CombatView.Point(State.Layout.Grid.Center(flag.Cell)), rally == flag.Id,
                    () => { rally = flag.Id; Controls(); });

            var towers = Row(panel);
            towers.Add(new Label("Bệ " + slot));
            foreach (var tower in config.Towers)
            {
                string title = tower.Id switch { "bolt_tower" => "Nỏ", "cannon_tower" => "Pháo", _ => "Băng" };
                Add(towers, title + " · " + tower.Cost, () => Submit(new DeployCommand.PlaceTower(Wave, slot, tower.Id)));
            }
            Add(towers, "Nâng · " + config.Upgrade.Cost, () => Submit(new DeployCommand.UpgradeTower(Wave, slot)));
            Add(towers, "Bắt đầu đợt", () => { Clear(); running = true; message.text = ""; });
            var squads = Row(panel);
            squads.Add(new Label("Tập kết " + rally));
            int id = State.Squads.Select(x => x.SquadId).DefaultIfEmpty().Max() + 1;
            foreach (var type in config.Squads.Types)
            {
                string title = type.Id switch
                {
                    "guard_squad" => "Cận vệ", "archer_squad" => "Cung thủ",
                    "cannon_squad" => "Pháo thủ", _ => "Băng"
                };
                Add(squads, title + " · " + type.Cost,
                    () => Submit(new DeployCommand.BuySquad(Wave, id, type.Id, rally)));
            }
            foreach (var team in State.Squads.Where(x => x.Robots.Any(r => r.Hp > 0)))
                Add(squads, (squad == team.SquadId ? "✓ " : "") + "Đội " + team.SquadId,
                    () => { squad = team.SquadId; Controls(); });
            Add(squads, "Đổi điểm", () => Submit(new DeployCommand.SetRallyPoint(Wave, squad, rally)));
        }

        private void Replay(int wave)
        {
            Bind(CombatReplay.Create(config, Vectors, wave, out expected, out ticks));
            shot = false;
            running = true;
            peak = 0;
        }

        private void Update()
        {
            if (running)
            {
                if (measure && State.TickCount > 0) samples.Add(Time.unscaledDeltaTime);
                view.Advance(Time.deltaTime);
                peak = Mathf.Max(peak, State.Enemies.Count);
                if (State.IsFinished) Finish();
            }
            view.Render();
            if (output != null && !measure && !shot && State.TickCount >= (Wave == 1 ? 472 : Wave == 3 ? 537 : ticks / 2))
            {
                shot = true;
                CaptureFrame(Path.Combine(output, $"wave-{Wave}.rgb"));
            }
            var current = (Wave, State.TownHallHp, State.ReinforcementRemaining, State.Enemies.Count, fast);
            if (lastHud != current)
            {
                lastHud = current;
                status.text = $"Đợt {Wave}    Nhà chính {State.TownHallHp * config.BaseHpDisplayMultiplier}" +
                    $"    Tiếp viện {State.ReinforcementRemaining}    Quái {State.Enemies.Count}    {(fast ? 2 : 1)}×";
            }
            foreach (var marker in markers)
            {
                var point = RuntimePanelUtils.CameraTransformWorldToPanel(root.panel, marker.point, ViewCamera);
                marker.button.style.left = point.x - 24;
                marker.button.style.top = point.y - 17;
            }
        }

        private void CaptureFrame(string path)
        {
            const int width = 1920, height = 1080, stride = width * 3;
            var previousTarget = ViewCamera.targetTexture;
            var previousActive = RenderTexture.active;
            var target = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Texture2D image = null;
            try
            {
                ViewCamera.targetTexture = target;
                ViewCamera.Render();
                RenderTexture.active = target;
                image = new Texture2D(width, height, TextureFormat.RGB24, false);
                image.ReadPixels(new Rect(0, 0, width, height), 0, 0, false);
                // The player lacks ImageConversion. Write top-down RGB rows for capture-combat.ps1.
                byte[] pixels = image.GetRawTextureData();
                using var stream = File.Create(path);
                for (int y = height - 1; y >= 0; --y)
                    stream.Write(pixels, y * stride, stride);
            }
            finally
            {
                ViewCamera.targetTexture = previousTarget;
                RenderTexture.active = previousActive;
                if (image != null) Destroy(image);
                RenderTexture.ReleaseTemporary(target);
            }
        }

        private void Finish()
        {
            running = false;
            var result = State.GetResult();
            Debug.Log($"COMBAT wave={Wave} ticks={State.TickCount} simHash={result.SimHash}");
            if (output != null)
            {
                bool ok = result.SimHash == expected && ticks == State.TickCount &&
                    Screen.width == 1920 && Screen.height == 1080;
                string line = $"wave={Wave} ticks={State.TickCount} peak={peak} simHash={result.SimHash} " +
                    $"expected={expected} high={Screen.width}x{Screen.height} match={ok}";
                if (measure)
                {
                    samples.Sort();
                    int count = Mathf.Max(1, Mathf.CeilToInt(samples.Count * .01f));
                    float low = 1f / samples.Skip(samples.Count - count).Average();
                    line += $" fps={1f / samples.Average():F2} low1={low:F2} frames={samples.Count}";
                }
                File.AppendAllText(Path.Combine(output, measure ? "fps.txt" : "hashes.txt"), line + Environment.NewLine);
                if (!ok || Wave == 3) UnityEngine.Application.Quit(ok ? 0 : 2);
                else Replay(Wave + 1);
                return;
            }
            view.Effect(result.Won ? "SFX-WIN" : "SFX-LOSE", Focus);
            if (result.Won && Wave < config.Waves.Count)
            {
                message.text = "Đã giữ đảo!";
                Add(Row(panel), "Triển khai đợt sau", () => Deploy(State));
            }
            else
            {
                message.text = result.Won ? "Giữ đảo thành công!" : "Nhà chính đã sập";
                Add(Row(panel), "Chơi lại", () => Deploy(null));
            }
        }

        private void OnDestroy() => view?.Dispose();
#endif
    }
}
