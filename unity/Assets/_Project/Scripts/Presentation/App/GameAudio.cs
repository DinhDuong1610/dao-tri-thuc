#if UNITY_EDITOR || DEVELOPMENT_BUILD
using DaoTriThuc.Presentation.Fx;
using UnityEngine;
using UnityEngine.UIElements;

namespace DaoTriThuc.Presentation.App
{
    public sealed partial class GameApp
    {
        public FxCatalog Sounds;
        AudioSource islandMusic, battleMusic, uiSounds;
        float mix, musicGain = .3f;

        void InitializeAudio()
        {
            if (!FindFirstObjectByType<AudioListener>()) gameObject.AddComponent<AudioListener>();
            uiSounds = gameObject.AddComponent<AudioSource>();
            AudioSource Track(string id)
            {
                var source = gameObject.AddComponent<AudioSource>();
                source.volume = 0;
                source.loop = true;
                if (Sounds && Sounds.TryGet(id, out var cue) && cue.Clips.Length > 0)
                {
                    source.clip = cue.Clips[0];
                    source.Play();
                }
                return source;
            }
            islandMusic = Track("BGM-ISLAND");
            battleMusic = Track("BGM-BATTLE");
            ApplyAudio();
            root.RegisterCallback<PointerDownEvent>(e =>
            {
                if (e.target is VisualElement target &&
                    (target is Button || target.GetFirstAncestorOfType<Button>() != null)) Cue("SFX-UI-CLICK");
            }, TrickleDown.TrickleDown);
            root.RegisterCallback<NavigationSubmitEvent>(e =>
            {
                if (e.target is Button) Cue("SFX-UI-CLICK");
            }, TrickleDown.TrickleDown);
        }

        void ApplyAudio()
        {
            uiSounds.volume = options.EffectsGain;
            view?.ConfigureEffects(options.EffectsGain, options.reducedMotion);
            UpdateMusic();
        }

        void UpdateMusic()
        {
            if (!islandMusic) return;
            mix = Mathf.MoveTowards(mix, ScreenId == "SCR-PVE" ? 1 : 0, Time.unscaledDeltaTime);
            musicGain = Mathf.MoveTowards(musicGain, ScreenId == "SCR-RESULT" ? .18f : .3f, Time.unscaledDeltaTime * .2f);
            float gain = options.MusicGain * musicGain;
            islandMusic.volume = gain * (1 - mix);
            battleMusic.volume = gain * mix;
        }

        void Cue(string id)
        {
            if (Sounds && Sounds.TryGet(id, out var cue) && cue.Clips.Length > 0)
                uiSounds.PlayOneShot(cue.Clips[0], cue.Volume);
        }
    }
}
#endif
