// Mars Colony: Mission Survival - NASA Space Apps Challenge 2026 (Junior Astronaut Mission Trainer).
// AI-assisted code: generated with Claude (Anthropic) via Claude Code. See AI_USAGE_DISCLOSURE.md.
using System.Collections.Generic;
using UnityEngine;

namespace MarsColony
{
    public enum AudioCue { Click, Place, Invalid, Complete, Alert, Critical, Success, Failure, Notify }

    /// <summary>
    /// Procedurally synthesised UI sounds and a soft wind ambience, so the project needs no
    /// audio assets. A static entry point is justified here: any UI element may trigger a cue.
    /// </summary>
    public class AudioFeedback : MonoBehaviour
    {
        static AudioFeedback instance;
        AudioSource sfx, ambience;
        readonly Dictionary<AudioCue, AudioClip> clips = new Dictionary<AudioCue, AudioClip>();
        const int Rate = 44100;
        [Range(0, 1)] public float volume = 0.6f;

        void Awake()
        {
            if (instance != null && instance != this) { Destroy(this); return; }
            instance = this;
            sfx = gameObject.AddComponent<AudioSource>();
            sfx.playOnAwake = false;
            ambience = gameObject.AddComponent<AudioSource>();
            ambience.loop = true;
            ambience.volume = 0.12f;
            ambience.clip = Wind(6f);
            ambience.Play();

            clips[AudioCue.Click] = Tone(new[] { 880f }, 0.05f, 0.25f);
            clips[AudioCue.Place] = Tone(new[] { 440f, 660f }, 0.09f, 0.35f);
            clips[AudioCue.Invalid] = Tone(new[] { 220f, 180f }, 0.1f, 0.35f, square: true);
            clips[AudioCue.Complete] = Tone(new[] { 523f, 659f, 784f }, 0.08f, 0.35f);
            clips[AudioCue.Notify] = Tone(new[] { 740f, 988f }, 0.06f, 0.25f);
            clips[AudioCue.Alert] = Tone(new[] { 660f, 440f, 660f, 440f }, 0.12f, 0.35f, square: true);
            clips[AudioCue.Critical] = Tone(new[] { 880f, 0f, 880f, 0f, 880f }, 0.1f, 0.35f, square: true);
            clips[AudioCue.Success] = Tone(new[] { 523f, 659f, 784f, 1046f }, 0.16f, 0.4f);
            clips[AudioCue.Failure] = Tone(new[] { 392f, 330f, 262f, 196f }, 0.22f, 0.4f);
        }

        public static void Play(AudioCue cue)
        {
            if (instance == null || instance.sfx == null) return;
            if (instance.clips.TryGetValue(cue, out var c)) instance.sfx.PlayOneShot(c, instance.volume);
        }

        public static void SetAmbienceStorm(float storm)
        {
            if (instance == null || instance.ambience == null) return;
            instance.ambience.volume = Mathf.Lerp(0.12f, 0.45f, storm);
            instance.ambience.pitch = Mathf.Lerp(1f, 1.35f, storm);
        }

        static AudioClip Tone(float[] notes, float noteLen, float amp, bool square = false)
        {
            int perNote = Mathf.CeilToInt(noteLen * Rate);
            var data = new float[perNote * notes.Length];
            for (int n = 0; n < notes.Length; n++)
            {
                float f = notes[n];
                for (int i = 0; i < perNote; i++)
                {
                    float t = (float)i / Rate;
                    float env = Mathf.Min(1f, i / (Rate * 0.004f)) * Mathf.Exp(-4f * i / perNote);
                    float w = f <= 0f ? 0f : Mathf.Sin(2f * Mathf.PI * f * t);
                    if (square) w = Mathf.Sign(w) * 0.5f;
                    data[n * perNote + i] = w * env * amp;
                }
            }
            var clip = AudioClip.Create("cue", data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static AudioClip Wind(float seconds)
        {
            int len = Mathf.CeilToInt(seconds * Rate);
            var data = new float[len];
            var rng = new System.Random(3);
            float lp = 0f, lp2 = 0f;
            for (int i = 0; i < len; i++)
            {
                float white = (float)rng.NextDouble() * 2f - 1f;
                lp += (white - lp) * 0.02f;
                lp2 += (lp - lp2) * 0.05f;
                float gust = 0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * i / len * 2f) * Mathf.Sin(2f * Mathf.PI * i / len * 3f);
                data[i] = lp2 * 3.5f * gust;
            }
            // Cross-fade the loop seam.
            int fade = Rate / 4;
            for (int i = 0; i < fade; i++)
            {
                float k = (float)i / fade;
                data[i] = data[i] * k + data[len - fade + i] * (1f - k);
            }
            System.Array.Resize(ref data, len - fade);
            var clip = AudioClip.Create("wind", data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
