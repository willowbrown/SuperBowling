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
        private AudioSource[] clacks;
        private AudioSource fanfareSource;
        private AudioSource motorSource;
        private AudioClip clack, strike, spare, gutter;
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

            clack = Clip("Clack", 0.18f, t =>
                (Noise() * 0.5f + Mathf.Sin(t * 2f * Mathf.PI * 1150f) * 0.35f + Mathf.Sin(t * 2f * Mathf.PI * 2350f) * 0.2f)
                * Mathf.Exp(-t * 32f));

            gutter = Clip("Gutter", 0.6f, t => Mathf.Sin(t * 2f * Mathf.PI * (180f - 160f * t)) * Mathf.Exp(-t * 4f) * 0.7f);
            strike = Arpeggio("Strike", new[] { 523f, 659f, 784f, 1047f, 784f, 1047f }, 0.11f);
            spare = Arpeggio("Spare", new[] { 523f, 659f, 784f }, 0.13f);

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
            clacks = new AudioSource[10];
            for (int i = 0; i < clacks.Length; i++) clacks[i] = Source();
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
            var s = clacks[next++ % clacks.Length];
            s.pitch = Random.Range(0.8f, 1.2f);
            s.PlayOneShot(clack, Ambient ? loudness * 0.12f : loudness);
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

        private static AudioClip Arpeggio(string name, float[] notes, float length)
        {
            return Clip(name, notes.Length * length + 0.3f, t =>
            {
                int i = Mathf.Min((int)(t / length), notes.Length - 1);
                float local = t - i * length;
                float wave = Mathf.Sin(t * 2f * Mathf.PI * notes[i]) + 0.3f * Mathf.Sin(t * 4f * Mathf.PI * notes[i]);
                return wave * Mathf.Exp(-local * 6f) * 0.4f;
            });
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
