using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace DaoTriThuc.Presentation.App
{
    [Serializable]
    public sealed class PlayerOptions
    {
        public bool music = true, effects = true, reducedMotion;
        public float musicLevel = 75, effectsLevel = 85;
        public string quality;
        public int width, height;
        public FullScreenMode mode;
        public float MusicGain => music ? Mathf.Clamp01(musicLevel / 100) : 0;
        public float EffectsGain => effects ? Mathf.Clamp01(effectsLevel / 100) : 0;

        public static PlayerOptions Load(string key)
        {
            var value = new PlayerOptions();
            if (PlayerPrefs.HasKey(key)) JsonUtility.FromJsonOverwrite(PlayerPrefs.GetString(key), value);
            return value;
        }

        public void Save(string key)
        {
            PlayerPrefs.SetString(key, JsonUtility.ToJson(this));
            PlayerPrefs.Save();
        }
    }

    public sealed partial class GameApp
    {
        PlayerOptions options;
        string OptionsKey => preferenceScope + "settings";
        static readonly FullScreenMode[] Modes =
            { FullScreenMode.ExclusiveFullScreen, FullScreenMode.FullScreenWindow, FullScreenMode.Windowed };

        void InitializeOptions()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (Environment.GetCommandLineArgs().Contains("-captureFlow")) preferenceScope = "capture.";
#endif
            options = PlayerOptions.Load(OptionsKey);
            int quality = Array.IndexOf(QualitySettings.names, options.quality);
            if (quality >= 0) QualitySettings.SetQualityLevel(quality);
            if (options.width > 0 && options.height > 0 && Modes.Contains(options.mode) &&
                (Screen.resolutions.Any(r => r.width == options.width && r.height == options.height) ||
                 options.mode == FullScreenMode.Windowed && options.width <= Screen.currentResolution.width &&
                 options.height <= Screen.currentResolution.height))
                Screen.SetResolution(options.width, options.height, options.mode);
            InitializeAudio();
            root.RegisterCallback<KeyDownEvent>(e =>
            {
                if (Busy) return;
                bool enter = e.keyCode is KeyCode.Return or KeyCode.KeypadEnter;
                if (e.keyCode == KeyCode.Escape)
                {
                    switch (OverlayId)
                    {
                        case "OVL-TUTORIAL": FinishTutorial(true); break;
                        case "OVL-CREDITS": Settings(); break;
                        case "OVL-SETTINGS": Close(); break;
                        case "OVL-CONFIRM": cancelConfirm?.Invoke(); break;
                        default: return;
                    }
                }
                else if (enter && OverlayId == "OVL-TUTORIAL")
                {
                    if (e.target == overlay.Q("btn-skip")) FinishTutorial(true);
                    else AdvanceTutorial();
                }
                else return;
                e.StopImmediatePropagation();
            }, TrickleDown.TrickleDown);
        }

        void Settings() => ShowSettings(new Vector2Int(Screen.width, Screen.height), Screen.fullScreenMode);

        void ShowSettings(Vector2Int current, FullScreenMode currentMode)
        {
            var panel = Open("OVL-SETTINGS");
            Set(panel, "lbl-account", student.DisplayName);
            var close = Bind(panel, "btn-close", Close);
            panel.schedule.Execute(close.Focus);
            Bind(panel, "btn-logout", () => Confirm(vi["settings.logout"], Login, Settings));
            Bind(panel, "btn-quit", () => Confirm(vi["settings.quit"], () => UnityEngine.Application.Quit(), Settings));
            Bind(panel, "btn-replay-tutorial", Replay).SetEnabled(ScreenId != "SCR-PVE");
            Bind(panel, "btn-credits", Credits);

            void AudioControl(string id, bool active, float level, Action<bool, float> change)
            {
                var toggle = Need<Toggle>(panel, "tgl-" + id);
                var slider = Need<Slider>(panel, "sld-" + id);
                toggle.SetValueWithoutNotify(active);
                slider.SetValueWithoutNotify(level);
                void Apply()
                {
                    change(toggle.value, slider.value);
                    ApplyAudio();
                    PlayerPrefs.SetString(OptionsKey, JsonUtility.ToJson(options));
                }
                toggle.RegisterValueChangedCallback(_ => Apply());
                slider.RegisterValueChangedCallback(_ => Apply());
            }
            AudioControl("music", options.music, options.musicLevel, (on, level) => (options.music, options.musicLevel) = (on, level));
            AudioControl("sfx", options.effects, options.effectsLevel, (on, level) => (options.effects, options.effectsLevel) = (on, level));
            panel.RegisterCallback<DetachFromPanelEvent>(_ => options.Save(OptionsKey));
            var motion = Need<Toggle>(panel, "tgl-reduce-motion");
            motion.SetValueWithoutNotify(options.reducedMotion);
            motion.RegisterValueChangedCallback(e =>
            {
                options.reducedMotion = e.newValue;
                if (rig) rig.ReducedMotion = e.newValue;
                ApplyAudio();
                options.Save(OptionsKey);
            });

            var quality = Need<DropdownField>(panel, "dd-quality");
            quality.choices = QualitySettings.names.Select(q => q switch
            {
                "Low" => vi["ovl-settings.dd-quality.low"],
                "Medium" => vi["ovl-settings.dd-quality.medium"],
                "High" => vi["ovl-settings.dd-quality.high"],
                _ => q
            }).ToList();
            quality.SetValueWithoutNotify(quality.choices[QualitySettings.GetQualityLevel()]);
            quality.RegisterValueChangedCallback(e =>
            {
                int index = quality.choices.IndexOf(e.newValue);
                QualitySettings.SetQualityLevel(index);
                options.quality = QualitySettings.names[index];
                options.Save(OptionsKey);
            });
            var sizes = Screen.resolutions.Select(r => new Vector2Int(r.width, r.height)).Append(current).Distinct().ToList();
            var resolution = Need<DropdownField>(panel, "dd-resolution");
            resolution.choices = sizes.Select(s => $"{s.x}×{s.y}").ToList();
            resolution.SetValueWithoutNotify(resolution.choices[sizes.IndexOf(current)]);
            var mode = Need<DropdownField>(panel, "dd-window-mode");
            mode.choices = new[] { "fullscreen", "borderless", "windowed" }
                .Select(k => vi["ovl-settings.dd-window-mode." + k]).ToList();
            mode.SetValueWithoutNotify(mode.choices[Math.Max(0, Array.IndexOf(Modes, currentMode))]);
            resolution.RegisterValueChangedCallback(e => PreviewDisplay(sizes[resolution.choices.IndexOf(e.newValue)], Modes[mode.index]));
            mode.RegisterValueChangedCallback(e => PreviewDisplay(current, Modes[mode.choices.IndexOf(e.newValue)]));
        }

        void PreviewDisplay(Vector2Int size, FullScreenMode mode)
        {
            int width = Screen.width, height = Screen.height;
            var previous = Screen.fullScreenMode;
            Screen.SetResolution(size.x, size.y, mode);
            double deadline = Time.realtimeSinceStartupAsDouble + 10;
            void Restore()
            {
                Screen.SetResolution(width, height, previous);
                // Screen dimensions update at the end of the frame.
                ShowSettings(new Vector2Int(width, height), previous);
            }
            Confirm("", () =>
            {
                if (Time.realtimeSinceStartupAsDouble >= deadline) { Restore(); return; }
                options.width = size.x;
                options.height = size.y;
                options.mode = mode;
                options.Save(OptionsKey);
                ShowSettings(size, mode);
            }, Restore);
            var dialog = overlay;
            void CountdownDisplay()
            {
                int seconds = (int)Math.Ceiling(deadline - Time.realtimeSinceStartupAsDouble);
                if (seconds <= 0) { cancelConfirm(); return; }
                Set(dialog, "lbl-confirm-body", vi["ovl-settings.dd-resolution.confirm"].Replace("{n}", seconds.ToString()));
            }
            CountdownDisplay();
            dialog.schedule.Execute(CountdownDisplay).Every(100);
        }
    }
}
