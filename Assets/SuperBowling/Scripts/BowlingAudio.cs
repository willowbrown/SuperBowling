using UnityEngine;

namespace SuperBowling
{
    /// <summary>All sounds are synthesised at startup, so the project ships no audio files.</summary>
    public class BowlingAudio : MonoBehaviour
    {
        private const int Rate = 44100;

        /// <summary>Distant lanes: faint pin clatter only.</summary>
        public bool Ambient;

        private AudioSource rollSource;
        private AudioSource[] voices;
        private AudioSource fanfareSource;
        private AudioSource motorSource;
        private AudioClip[] clacks;
        private AudioClip strike, spare, gutter;
        private int next;
        private float lastClack;

        public void Build()
        {
            var random = new System.Random(3);
            float Noise() => (float)random.NextDouble() * 2f - 1f;

            // Rumble: heavily low-passed noise.
            float low = 0f;
            var rumble = Clip("Roll", 2f, t =>
            {
                low += (Noise() - low) * 0.025f;
                return low * 2.6f;
            });

            clacks = new AudioClip[8];
            for (int i = 0; i < clacks.Length; i++) clacks[i] = PinKnock(random);

            gutter = Clip("Gutter", 0.6f, t => Mathf.Sin(t * 2f * Mathf.PI * (180f - 160f * t)) * Mathf.Exp(-t * 4f) * 0.7f);
            // A full cheer for a strike, a shorter, thinner round of clapping for a spare.
            strike = Applause("Strike", random, 2.4f, 420, 0.5f);
            spare = Applause("Spare", random, 1.5f, 170, 0f);

            rollSource = Source();
            rollSource.clip = rumble;
            rollSource.loop = true;
            rollSource.volume = 0f;
            rollSource.Play();

            fanfareSource = Source();

            // Pinsetter motor: a low buzz that loops cleanly.
            motorSource = Source();
            motorSource.clip = Clip("Motor", 1f, t =>
                (Mathf.Sin(t * 2f * Mathf.PI * 90f) + 0.5f * Mathf.Sin(t * 2f * Mathf.PI * 180f) + Noise() * 0.25f) * 0.3f);
            motorSource.loop = true;
            motorSource.volume = 0.35f;
            voices = new AudioSource[12];
            for (int i = 0; i < voices.Length; i++) voices[i] = Source();
        }

        public void Roll(float amount)
        {
            if (Ambient) return;
            rollSource.volume = amount * 0.55f;
            rollSource.pitch = 0.7f + amount * 0.6f;
        }

        public void Motor(bool on)
        {
            if (Ambient) return;
            if (on == motorSource.isPlaying) return;
            if (on) motorSource.Play();
            else motorSource.Stop();
        }

        public void Clack(float loudness)
        {
            if (Time.unscaledTime - lastClack < 0.012f) return;
            lastClack = Time.unscaledTime;
            var s = voices[next++ % voices.Length];
            // Harder hits sound deeper and fuller.
            s.pitch = Random.Range(0.85f, 1.15f) * Mathf.Lerp(1.1f, 0.9f, loudness);
            s.PlayOneShot(clacks[Random.Range(0, clacks.Length)], Ambient ? loudness * 0.12f : loudness);
        }

        public void Strike() => fanfareSource.PlayOneShot(strike, 0.6f);
        public void Spare() => fanfareSource.PlayOneShot(spare, 0.6f);
        public void Gutter() => fanfareSource.PlayOneShot(gutter, 0.7f);

        private AudioSource Source()
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false;
            return s;
        }

        /// <summary>
        /// Wood on wood: a sharp crack of noise and a hollow knock that dies almost at once, then a softer
        /// second tap as the pin rattles. Pure, lasting tones would ring like chimes.
        /// </summary>
        private static AudioClip PinKnock(System.Random random)
        {
            float Between(float a, float b) => a + (float)random.NextDouble() * (b - a);

            var data = new float[(int)(0.16f * Rate)];
            void Hit(float start, float strength)
            {
                float body = Between(330f, 480f);
                float low = 0f, lower = 0f;
                for (int i = (int)(start * Rate); i < data.Length; i++)
                {
                    float t = i / (float)Rate - start;
                    // The difference of two low-passes keeps the middle of the noise: a dry crack, no hiss.
                    float noise = Between(-1f, 1f);
                    low += (noise - low) * 0.45f;
                    lower += (noise - lower) * 0.08f;
                    float crack = (low - lower) * 1.6f * Mathf.Exp(-t * 130f);
                    float knock = Mathf.Sin(t * 2f * Mathf.PI * body) * 0.55f * Mathf.Exp(-t * 70f)
                        + Mathf.Sin(t * 2f * Mathf.PI * body * 2.37f) * 0.25f * Mathf.Exp(-t * 130f)
                        + Mathf.Sin(t * 2f * Mathf.PI * body * 0.46f) * 0.35f * Mathf.Exp(-t * 55f);
                    data[i] += (crack + knock) * strength * Mathf.Min(1f, t * 1500f);
                }
            }

            Hit(0f, 0.85f);
            Hit(Between(0.028f, 0.07f), Between(0.2f, 0.4f));

            for (int i = 0; i < data.Length; i++) data[i] = Mathf.Clamp(data[i], -1f, 1f);
            var clip = AudioClip.Create("Pin", data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>Many hand claps scattered over a swell, with an optional roar of voices underneath.</summary>
        private static AudioClip Applause(string name, System.Random random, float seconds, int claps, float roar)
        {
            float Between(float a, float b) => a + (float)random.NextDouble() * (b - a);

            var data = new float[(int)(seconds * Rate)];
            for (int c = 0; c < claps; c++)
            {
                // Most claps come early, then they thin out.
                float at = Mathf.Pow(Between(0f, 1f), 1.5f) * (seconds - 0.05f);
                float strength = Between(0.1f, 0.32f) * Mathf.Min(1f, 0.3f + at * 6f) * (1f - at / seconds);
                float sharp = Between(0.2f, 0.6f);
                float low = 0f, lower = 0f;
                int start = (int)(at * Rate);
                for (int i = 0; i < Rate / 40 && start + i < data.Length; i++)
                {
                    float noise = Between(-1f, 1f);
                    low += (noise - low) * sharp;
                    lower += (noise - lower) * 0.1f;
                    data[start + i] += (low - lower) * strength * Mathf.Exp(-i * 260f / Rate) * 2f;
                }
            }

            // The roar is noise kept to the range of voices.
            float voice = 0f, floor = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)Rate;
                float noise = Between(-1f, 1f);
                voice += (noise - voice) * 0.11f;
                floor += (noise - floor) * 0.035f;
                float swell = Mathf.Min(1f, t / 0.25f) * Mathf.Clamp01(1f - t / seconds);
                float waver = 1f + 0.25f * Mathf.Sin(t * 23f) * Mathf.Sin(t * 7f);
                data[i] = Mathf.Clamp(data[i] + (voice - floor) * swell * waver * roar * 1.6f, -1f, 1f);
            }

            var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip Clip(string name, float seconds, System.Func<float, float> sample)
        {
            var data = new float[(int)(seconds * Rate)];
            for (int i = 0; i < data.Length; i++) data[i] = Mathf.Clamp(sample(i / (float)Rate), -1f, 1f);
            var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
