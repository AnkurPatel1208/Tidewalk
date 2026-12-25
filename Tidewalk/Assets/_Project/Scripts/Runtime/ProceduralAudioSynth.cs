using System;
using UnityEngine;

namespace Tidewalk.Runtime
{
    /// <summary>
    /// Generates calm, warm, studio-soft procedural AudioClips at runtime so Tidewalk has
    /// full ambient music + SFX out-of-the-box with zero external downloads required.
    /// Any downloaded CC0 clip assigned on AudioManager overrides the synth seamlessly.
    /// </summary>
    public static class ProceduralAudioSynth
    {
        private const int SampleRate = 22050; // Crisp yet tiny memory footprint for mobile!

        // Warm pentatonic frequencies (C major / A minor / D major / F major feel per world).
        private static readonly float[][] WorldScales =
        {
            new[] { 261.63f, 293.66f, 329.63f, 392.00f, 440.00f }, // W1 Dusk Lilac (C pent)
            new[] { 293.66f, 329.63f, 369.99f, 440.00f, 493.88f }, // W2 Sunrise Coral (D pent)
            new[] { 246.94f, 277.18f, 329.63f, 369.99f, 440.00f }, // W3 Mint Lagoon (E/A feel)
            new[] { 220.00f, 261.63f, 293.66f, 329.63f, 392.00f }, // W4 Golden Hour (Am pent)
            new[] { 233.08f, 261.63f, 293.66f, 349.23f, 392.00f }, // W5 Amber Lantern (Bb pent)
            new[] { 349.23f, 392.00f, 440.00f, 523.25f, 587.33f }, // W6 Rose Quartz (F pent)
            new[] { 196.00f, 220.00f, 246.94f, 293.66f, 329.63f }, // W7 Seafoam Mist (G pent)
            new[] { 207.65f, 233.08f, 261.63f, 311.13f, 349.23f }, // W8 Midnight Indigo (Ab pent)
            new[] { 261.63f, 293.66f, 349.23f, 392.00f, 440.00f }, // W9 Terracotta Dusk
            new[] { 329.63f, 392.00f, 440.00f, 493.88f, 587.33f }  // W10 Aurora Pearl
        };

        public static float[] GetScaleForWorld(int worldIndex)
        {
            return WorldScales[Mathf.Abs(worldIndex) % WorldScales.Length];
        }

        /// <summary>
        /// Seamless 8-second layered ambient pad + sparse soft piano-bell notes keyed to worldIndex.
        /// </summary>
        public static AudioClip CreateAmbientLoop(int worldIndex)
        {
            float duration = 8.0f;
            int samples = Mathf.RoundToInt(SampleRate * duration);
            var data = new float[samples];
            float[] scale = GetScaleForWorld(worldIndex);

            // Pad chord frequencies (root, fifth, octave)
            float root = scale[0] * 0.5f;
            float fifth = scale[3] * 0.5f;
            float ninth = scale[1];

            // Sparse calming bell-piano motif notes inside the 8s loop.
            float[] noteTimes = { 0.4f, 2.2f, 4.1f, 5.9f };
            int[] noteIdx = { 0, 2, 4, 1 };

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)SampleRate;
                float loopPhase = t / duration;

                // Soft breathing pad envelope that wraps seamlessly at 0 and 1.
                float breath = 0.72f + 0.28f * Mathf.Sin(loopPhase * Mathf.PI * 2f);
                float pad = (
                    Mathf.Sin(2f * Mathf.PI * root * t) * 0.38f +
                    Mathf.Sin(2f * Mathf.PI * (root * 1.003f) * t) * 0.18f +
                    Mathf.Sin(2f * Mathf.PI * fifth * t) * 0.22f +
                    Mathf.Sin(2f * Mathf.PI * ninth * t) * 0.10f
                ) * 0.26f * breath;

                // Add gentle bell-piano echoes.
                float bells = 0f;
                for (int n = 0; n < noteTimes.Length; n++)
                {
                    float dt = t - noteTimes[n];
                    if (dt < 0f) dt += duration;
                    if (dt < 3.2f)
                    {
                        float freq = scale[noteIdx[n]];
                        float env = Mathf.Exp(-dt * 1.65f) * Mathf.Clamp01(dt * 45f);
                        bells += (Mathf.Sin(2f * Mathf.PI * freq * dt) + 0.25f * Mathf.Sin(4f * Mathf.PI * freq * dt)) * env * 0.13f;
                    }
                }

                data[i] = Mathf.Clamp(pad + bells, -0.95f, 0.95f);
            }

            var clip = AudioClip.Create($"Ambient_World_{worldIndex + 1}", samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        public static AudioClip CreateWaterSlosh()
        {
            float duration = 0.58f;
            int samples = Mathf.RoundToInt(SampleRate * duration);
            var data = new float[samples];
            var rng = new System.Random(42);
            float lp = 0f;

            for (int i = 0; i < samples; i++)
            {
                float u = i / (float)samples;
                float env = Mathf.Sin(u * Mathf.PI) * Mathf.Pow(1f - u, 0.45f);
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                // Smooth low-pass filtered noise sweep creating calm water swell.
                float cutoff = Mathf.Lerp(0.06f, 0.18f, Mathf.Sin(u * Mathf.PI));
                lp += cutoff * (white - lp);
                data[i] = Mathf.Clamp(lp * env * 1.6f, -0.95f, 0.95f);
            }

            var clip = AudioClip.Create("SFX_WaterSlosh", samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        public static AudioClip CreateRaftCreak()
        {
            float duration = 0.34f;
            int samples = Mathf.RoundToInt(SampleRate * duration);
            var data = new float[samples];

            for (int i = 0; i < samples; i++)
            {
                float u = i / (float)samples;
                float t = i / (float)SampleRate;
                float env = Mathf.Sin(u * Mathf.PI) * Mathf.Exp(-u * 2.2f);
                float f = Mathf.Lerp(118f, 92f, u) + Mathf.Sin(t * 28f) * 6f;
                float tone = Mathf.Sin(2f * Mathf.PI * f * t) * 0.55f + Mathf.Sin(4f * Mathf.PI * f * t) * 0.25f;
                data[i] = Mathf.Clamp(tone * env * 0.45f, -0.95f, 0.95f);
            }

            var clip = AudioClip.Create("SFX_RaftCreak", samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        public static AudioClip CreateWoodFootstep()
        {
            float duration = 0.14f;
            int samples = Mathf.RoundToInt(SampleRate * duration);
            var data = new float[samples];
            var rng = new System.Random(101);

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)SampleRate;
                float u = i / (float)samples;
                float env = Mathf.Exp(-t * 34f) * Mathf.Clamp01(t * 280f);
                float knock = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(260f, 120f, u) * t) * 0.65f;
                float click = (float)(rng.NextDouble() * 2.0 - 1.0) * Mathf.Exp(-t * 95f) * 0.25f;
                data[i] = Mathf.Clamp((knock + click) * env * 0.65f, -0.95f, 0.95f);
            }

            var clip = AudioClip.Create("SFX_Footstep", samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        public static AudioClip CreateStonePlop()
        {
            float duration = 0.30f;
            int samples = Mathf.RoundToInt(SampleRate * duration);
            var data = new float[samples];

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)SampleRate;
                float u = i / (float)samples;
                // Classic gentle rising water droplet plop.
                float f = Mathf.Lerp(190f, 440f, u * u);
                float env = Mathf.Exp(-t * 14f) * Mathf.Clamp01(t * 140f);
                data[i] = Mathf.Clamp(Mathf.Sin(2f * Mathf.PI * f * t) * env * 0.45f, -0.95f, 0.95f);
            }

            var clip = AudioClip.Create("SFX_StonePlop", samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        public static AudioClip CreateChime(float freq = 523.25f)
        {
            float duration = 0.72f;
            int samples = Mathf.RoundToInt(SampleRate * duration);
            var data = new float[samples];

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)SampleRate;
                float env = Mathf.Exp(-t * 4.6f) * Mathf.Clamp01(t * 200f);
                float tone = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.75f
                           + Mathf.Sin(4f * Mathf.PI * freq * t) * 0.18f;
                data[i] = Mathf.Clamp(tone * env * 0.38f, -0.95f, 0.95f);
            }

            var clip = AudioClip.Create("SFX_Chime", samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        public static AudioClip CreateDoorShimmer()
        {
            float duration = 1.6f;
            int samples = Mathf.RoundToInt(SampleRate * duration);
            var data = new float[samples];
            float[] notes = { 523.25f, 659.25f, 783.99f, 1046.50f };

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)SampleRate;
                float sum = 0f;
                for (int n = 0; n < notes.Length; n++)
                {
                    float dt = t - n * 0.11f;
                    if (dt < 0f) continue;
                    float env = Mathf.Exp(-dt * 2.4f) * Mathf.Clamp01(dt * 120f);
                    sum += (Mathf.Sin(2f * Mathf.PI * notes[n] * dt)
                          + 0.2f * Mathf.Sin(4f * Mathf.PI * notes[n] * dt)) * env * 0.22f;
                }
                data[i] = Mathf.Clamp(sum, -0.95f, 0.95f);
            }

            var clip = AudioClip.Create("SFX_DoorShimmer", samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        public static AudioClip CreateFloodBloop()
        {
            float duration = 0.28f;
            int samples = Mathf.RoundToInt(SampleRate * duration);
            var data = new float[samples];

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)SampleRate;
                float u = i / (float)samples;
                float f = Mathf.Lerp(260f, 145f, u);
                float env = Mathf.Sin(u * Mathf.PI) * Mathf.Exp(-u * 1.8f);
                data[i] = Mathf.Clamp(Mathf.Sin(2f * Mathf.PI * f * t) * env * 0.36f, -0.95f, 0.95f);
            }

            var clip = AudioClip.Create("SFX_FloodBloop", samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
