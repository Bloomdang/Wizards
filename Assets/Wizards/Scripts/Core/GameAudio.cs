using System.Collections.Generic;
using UnityEngine;

namespace Wizards
{
    public enum Sfx { Swing, Hit, Kill, Experience, Hurt, Zap, Summon, Click, LevelUp, Boss, Slam, GameOver }

    /// <summary>Âm thanh tạm, tổng hợp bằng code. Có file thật thì gán vào Overrides trong Inspector.</summary>
    public class GameAudio : MonoBehaviour
    {
        [System.Serializable]
        public struct ClipOverride
        {
            public Sfx sound;
            public AudioClip clip;
        }

        enum Wave { Sine, Triangle, Square, Saw }

        const int SampleRate = 44100;
        const string MutedKey = "wizards.muted";
        static GameAudio instance;

        [SerializeField] AudioSource source;
        [SerializeField] ClipOverride[] overrides;
        [SerializeField] float minRepeatInterval = 0.05f;

        readonly Dictionary<Sfx, AudioClip> clips = new();
        readonly Dictionary<Sfx, float> lastPlayed = new();

        public static bool Muted
        {
            get => PlayerPrefs.GetInt(MutedKey, 0) == 1;
            set
            {
                PlayerPrefs.SetInt(MutedKey, value ? 1 : 0);
                AudioListener.volume = value ? 0f : 1f;
            }
        }

        void Awake()
        {
            instance = this;
            AudioListener.volume = Muted ? 0f : 1f;
            foreach (Sfx sound in System.Enum.GetValues(typeof(Sfx))) clips[sound] = Synthesize(sound);
            if (overrides == null) return;
            foreach (var entry in overrides)
                if (entry.clip) clips[entry.sound] = entry.clip;
        }

        void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        public static void Play(Sfx sound)
        {
            if (!instance || Muted) return;
            float now = Time.unscaledTime;
            if (instance.lastPlayed.TryGetValue(sound, out float last) && now - last < instance.minRepeatInterval) return;
            instance.lastPlayed[sound] = now;
            instance.source.PlayOneShot(instance.clips[sound]);
        }

        static AudioClip Synthesize(Sfx sound)
        {
            var samples = new float[(int)(SampleRate * 1.2f)];
            switch (sound)
            {
                case Sfx.Swing: Tone(samples, Wave.Triangle, 520, 150, 0.12f, 0.2f); break;
                case Sfx.Hit: Tone(samples, Wave.Square, 190, 70, 0.08f, 0.1f); break;
                case Sfx.Kill: Tone(samples, Wave.Triangle, 300, 60, 0.16f, 0.16f); break;
                case Sfx.Experience: Tone(samples, Wave.Sine, 880, 1250, 0.07f, 0.06f); break;
                case Sfx.Hurt: Tone(samples, Wave.Saw, 160, 55, 0.2f, 0.22f); break;
                case Sfx.Zap: Tone(samples, Wave.Saw, 1300, 180, 0.13f, 0.08f); break;
                case Sfx.Summon: Tone(samples, Wave.Sine, 220, 660, 0.3f, 0.14f); break;
                case Sfx.Click: Tone(samples, Wave.Sine, 600, 800, 0.06f, 0.14f); break;
                case Sfx.LevelUp: Melody(samples, new[] { 523f, 659f, 784f, 1046f }, 0.25f, 0.09f); break;
                case Sfx.Boss:
                    Tone(samples, Wave.Saw, 70, 45, 0.9f, 0.3f);
                    Tone(samples, Wave.Saw, 105, 60, 0.9f, 0.18f, 0.1f);
                    break;
                case Sfx.Slam: Tone(samples, Wave.Sine, 120, 28, 0.45f, 0.56f); break;
                case Sfx.GameOver: Melody(samples, new[] { 392f, 330f, 262f, 196f }, 0.4f, 0.2f); break;
            }
            var clip = AudioClip.Create(sound.ToString(), samples.Length, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        static void Melody(float[] samples, float[] notes, float duration, float gap)
        {
            for (int i = 0; i < notes.Length; i++) Tone(samples, Wave.Triangle, notes[i], notes[i], duration, 0.18f, i * gap);
        }

        static void Tone(float[] samples, Wave wave, float from, float to, float duration, float volume, float delay = 0f)
        {
            int start = (int)(delay * SampleRate), count = (int)(duration * SampleRate);
            float phase = 0f;
            for (int i = 0; i < count && start + i < samples.Length; i++)
            {
                float t = i / (float)count;
                phase = Mathf.Repeat(phase + from * Mathf.Pow(to / from, t) / SampleRate, 1f);
                float value = wave switch
                {
                    Wave.Sine => Mathf.Sin(phase * Mathf.PI * 2f),
                    Wave.Triangle => 1f - 4f * Mathf.Abs(phase - 0.5f),
                    Wave.Square => phase < 0.5f ? 1f : -1f,
                    _ => phase * 2f - 1f
                };
                samples[start + i] += value * volume * Mathf.Pow(0.001f, t);
            }
        }
    }
}
