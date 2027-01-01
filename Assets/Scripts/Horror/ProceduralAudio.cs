using UnityEngine;

namespace Raatiya.Horror
{
    /// <summary>
    /// Generates eerie placeholder sounds at runtime using AudioClip.Create
    /// so the prototype has working horror audio with zero external files.
    /// Replace any AudioSource clip in the Inspector later with custom recordings.
    /// </summary>
    public static class ProceduralAudio
    {
        private const int SampleRate = 22050;

        /// <summary>Creates an eerie metallic haveli/temple bell toll (approx 4.2 seconds).</summary>
        public static AudioClip CreateBellClip()
        {
            float duration = 4.2f;
            int samples = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[samples];

            // Slightly inharmonic bell partials for a haunted old-brass tone
            float[] freqs = { 196f, 392f, 548f, 784f, 1068f, 1390f };
            float[] amps = { 0.42f, 0.24f, 0.20f, 0.14f, 0.09f, 0.06f };
            float[] decays = { 0.72f, 0.95f, 1.3f, 1.8f, 2.5f, 3.2f };

            System.Random rng = new System.Random(314);

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)SampleRate;
                float value = 0f;

                for (int p = 0; p < freqs.Length; p++)
                {
                    float envelope = Mathf.Exp(-t * decays[p]);
                    // Subtle pitch wobble makes old bells feel unsettling
                    float wobble = Mathf.Sin(2f * Mathf.PI * 3.1f * t) * 0.8f;
                    value += Mathf.Sin(2f * Mathf.PI * (freqs[p] + wobble) * t) * amps[p] * envelope;
                }

                // Metallic clapper strike transient at the very start
                if (t < 0.06f)
                {
                    float strikeEnv = Mathf.Exp(-t * 65f);
                    float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                    value += noise * 0.35f * strikeEnv;
                }

                data[i] = Mathf.Clamp(value, -0.95f, 0.95f);
            }

            AudioClip clip = AudioClip.Create("Raatiya_Ghanti_Placeholder", samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>Creates a subtle looping night wind ambience.</summary>
        public static AudioClip CreateNightWindClip()
        {
            float duration = 5.0f;
            int samples = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[samples];

            System.Random rng = new System.Random(1987);
            float prev = 0f;
            float prev2 = 0f;

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)SampleRate;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                // Smooth low-pass filter to turn white noise into hollow night wind
                prev = Mathf.Lerp(prev, white, 0.035f);
                prev2 = Mathf.Lerp(prev2, prev, 0.02f);

                // Slow gust swelling that loops seamlessly
                float loopPhase = (i / (float)samples) * Mathf.PI * 2f;
                float gust = 0.55f + 0.45f * Mathf.Sin(loopPhase);
                data[i] = Mathf.Clamp(prev2 * 2.2f * gust, -0.6f, 0.6f);
            }

            // Short crossfade at seam for click-free looping
            int fadeLen = SampleRate / 5;
            for (int i = 0; i < fadeLen; i++)
            {
                float alpha = i / (float)fadeLen;
                data[samples - fadeLen + i] = Mathf.Lerp(data[samples - fadeLen + i], data[i], alpha);
            }

            AudioClip clip = AudioClip.Create("Raatiya_NightWind_Placeholder", samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>Creates a chilling low impact + dissonant whisper sting when ghost hits the player.</summary>
        public static AudioClip CreateGhostHitClip()
        {
            float duration = 0.85f;
            int samples = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[samples];
            System.Random rng = new System.Random(666);

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)SampleRate;
                float env = Mathf.Exp(-t * 4.2f);
                float sub = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(110f, 38f, t / duration) * t) * 0.55f;
                float screech = Mathf.Sin(2f * Mathf.PI * 690f * t) * Mathf.Sin(2f * Mathf.PI * 735f * t) * 0.28f;
                float breath = (float)(rng.NextDouble() * 2.0 - 1.0) * 0.25f;
                data[i] = Mathf.Clamp((sub + screech + breath) * env, -0.95f, 0.95f);
            }

            AudioClip clip = AudioClip.Create("Raatiya_GhostHit_Placeholder", samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>Creates a brief eerie hiss when the torch freezes the ghost.</summary>
        public static AudioClip CreateGhostFreezeClip()
        {
            float duration = 0.45f;
            int samples = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[samples];
            System.Random rng = new System.Random(909);
            float last = 0f;

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)SampleRate;
                float env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / duration));
                float n = (float)(rng.NextDouble() * 2.0 - 1.0);
                // Band-ish shimmer
                float high = n - last;
                last = n * 0.5f;
                float tone = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(520f, 210f, t / duration) * t) * 0.2f;
                data[i] = Mathf.Clamp((high * 0.16f + tone) * env, -0.7f, 0.7f);
            }

            AudioClip clip = AudioClip.Create("Raatiya_GhostFreeze_Placeholder", samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
