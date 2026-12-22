using System.Collections;
using UnityEngine;

namespace SuperBowling
{
    /// <summary>
    /// One neighbouring lane: a person who walks up and bowls with the same ball, pin and
    /// pinsetter physics as the player, keeping its own score on the sign above the lane.
    /// </summary>
    public class BotLane : MonoBehaviour
    {
        private static readonly string[] Names = { "JOHN", "JOAN", "ALEX", "WENDY", "FRED", "ALICE" };
        private static readonly Color[] Colors =
        {
            new Color(0.95f, 0.45f, 0.05f), new Color(0.1f, 0.75f, 0.75f), new Color(0.75f, 0.15f, 0.15f),
            new Color(0.35f, 0.75f, 0.15f), new Color(0.95f, 0.8f, 0.1f), new Color(0.6f, 0.3f, 0.9f)
        };

        private const float StartZ = -2.4f;
        private const float ReleaseZ = -0.4f;

        public BowlingScore Score { get; private set; } = new BowlingScore();
        public int BallsThrown { get; private set; }
        public int LastGame { get; private set; } // final score of the last full game

        private float laneX, error;
        private int laneNumber, look;
        private string botName;
        private TextMesh sign;
        private PinSet pins;
        private BallController ball;
        private Pinsetter setter;

        private BowlerFigure person;

        public void Build(int lane, TextMesh signText, BowlingAudio audio)
        {
            look = lane < 0 ? lane + Alley.SideLanes : lane + Alley.SideLanes - 1;
            laneNumber = lane + Alley.SideLanes + 1;
            laneX = lane * Alley.Spacing;
            botName = Names[look];
            error = 0.15f + 0.1f * ((look * 5) % 6);
            sign = signText;

            pins = new GameObject("Bot pins").AddComponent<PinSet>();
            pins.transform.SetParent(transform, false);
            pins.Build(audio, laneX);

            setter = new GameObject("Bot pinsetter").AddComponent<Pinsetter>();
            setter.transform.SetParent(transform, false);
            setter.Build(pins, audio, laneX);

            ball = new GameObject("Bot ball").AddComponent<BallController>();
            ball.transform.SetParent(transform, false);
            ball.Build(audio, laneX);
            ball.SetLook(Colors[look] * 0.6f, 14);

            person = new GameObject("Bowler").AddComponent<BowlerFigure>();
            person.transform.SetParent(transform, false);
            person.Build(look);
        }

        public void SetBowling(bool on)
        {
            StopAllCoroutines();
            setter.Abort();
            pins.Rack();
            Score = new BowlingScore();
            person.gameObject.SetActive(on);
            ball.gameObject.SetActive(on);
            sign.text = on ? botName + "  0" : "★ " + laneNumber + " ★";
            if (on) StartCoroutine(Bowl());
        }

        private IEnumerator Bowl()
        {
            // Stagger the lanes so the bots do not move in step.
            Stand(0f, StartZ);
            yield return new WaitForSeconds(0.5f + look * 1.3f);

            while (true)
            {
                float startX = Random.Range(-0.12f, 0.12f);
                yield return new WaitForSeconds(Random.Range(1f, 5f));

                // Approach: walking steps while the arm swings back, then a slide as it comes through.
                const float seconds = 1.8f;
                for (float t = 0f; t < seconds; t += Time.deltaTime)
                {
                    Approach(startX, t / seconds);
                    yield return null;
                }

                int before = pins.StandingCount();
                float aim = GameManager.PickAim(pins.StandingPositions(), laneX, startX, error);
                ball.Hold(startX);
                ball.Release(Random.Range(6.5f, 8.5f), aim, 0f);
                BallsThrown++;

                float time = 0f, done = -1f, still = 0f;
                while (true)
                {
                    time += Time.deltaTime;
                    // Follow through, then straighten up.
                    float k = Mathf.SmoothStep(0f, 1f, time / 0.35f);
                    float up = Mathf.SmoothStep(0f, 1f, (time - 1.1f) / 0.7f);
                    float arm = Mathf.Lerp(Mathf.Lerp(12f, 115f, k), 0f, up);
                    Slide(startX, 1f - up, arm, false);

                    var p = ball.Position;
                    if (done < 0f && (p.z > Alley.LaneEndZ + 0.1f || p.y < -0.25f || (time > 1f && ball.Speed < 0.08f) || time > 12f))
                        done = time;
                    if (done >= 0f)
                    {
                        still = pins.AllStill() ? still + Time.deltaTime : 0f;
                        if ((time - done > 1.2f && still > 0.6f) || time - done > 5f) break;
                    }
                    yield return null;
                }

                int knocked = Mathf.Max(0, before - pins.StandingCount());
                Score.AddRoll(knocked);
                sign.text = botName + "  " + Score.Total;
                ball.gameObject.SetActive(false);

                bool turnOver = Score.IsComplete || Score.Frame(Score.CurrentFrame).Count == 0;
                bool newRack = turnOver || (Score.PinsStanding == 10 && knocked > 0);
                bool set = false;
                setter.Cycle(newRack, () => set = true);

                // Turn round and walk back while the machine works.
                for (float t = 0f; t < 2.4f; t += Time.deltaTime)
                {
                    Walk(startX, Mathf.Lerp(ReleaseZ, StartZ, t / 2.4f), t * 6.5f, 180f);
                    yield return null;
                }
                Stand(startX, StartZ, 180f);
                while (!set) yield return null;

                if (Score.IsComplete)
                {
                    LastGame = Score.Total;
                    Score = new BowlingScore();
                }
                ball.gameObject.SetActive(true);
                Stand(startX, StartZ);
            }
        }

        private void Place(float startX, float z, float yaw)
        {
            float x = laneX + startX - BowlerFigure.ShoulderWidth;
            person.transform.SetPositionAndRotation(new Vector3(x, 0f, z), Quaternion.Euler(0f, yaw, 0f));
        }

        private void Stand(float startX, float z, float yaw = 0f)
        {
            Place(startX, z, yaw);
            person.Pose(0f, 0f, 0f, 0f, 3f, 0f, 6f, 0f, 10f);
            CarryBall();
        }

        private void Walk(float startX, float z, float phase, float yaw)
        {
            Place(startX, z, yaw);
            float s = Mathf.Sin(phase), c = Mathf.Cos(phase);
            person.Pose(s * 24f, Mathf.Max(0f, c) * 45f, -s * 24f, Mathf.Max(0f, -c) * 45f,
                5f, -s * 22f, 6f, s * 22f, 18f);
        }

        /// <summary>k runs from 0 at the start of the approach to 1 at the release.</summary>
        private void Approach(float startX, float k)
        {
            float z = Mathf.Lerp(StartZ, ReleaseZ, Mathf.SmoothStep(0f, 1f, k));
            float swing = k < 0.65f
                ? Mathf.Lerp(0f, -75f, Mathf.SmoothStep(0f, 1f, k / 0.65f))
                : Mathf.Lerp(-75f, 12f, (k - 0.65f) / 0.35f);
            float slide = Mathf.SmoothStep(0f, 1f, (k - 0.6f) / 0.4f);
            float s = Mathf.Sin(k * Mathf.PI * 4f) * (1f - slide), c = Mathf.Cos(k * Mathf.PI * 4f) * (1f - slide);

            Place(startX, z, 0f);
            // Left leg bends in front, right leg trails, left arm goes out for balance.
            person.Pose(
                Mathf.Lerp(s * 24f, 80f, slide), Mathf.Lerp(Mathf.Max(0f, c) * 45f, 85f, slide),
                Mathf.Lerp(-s * 24f, -55f, slide), Mathf.Lerp(Mathf.Max(0f, -c) * 45f, 10f, slide),
                Mathf.Lerp(8f, 60f, slide), Mathf.Lerp(-s * 20f, 10f, slide), Mathf.Lerp(8f, 70f, slide),
                swing, Mathf.Lerp(15f, 5f, slide));
            CarryBall();
        }

        /// <summary>The release pose; amount 1 is fully crouched, 0 is standing.</summary>
        private void Slide(float startX, float amount, float arm, bool holding)
        {
            Place(startX, ReleaseZ, 0f);
            person.Pose(80f * amount, 85f * amount, -55f * amount, 10f * amount,
                Mathf.Lerp(3f, 60f, amount), 10f * amount, Mathf.Lerp(6f, 70f, amount), arm, 8f);
            if (holding) CarryBall();
        }

        private void CarryBall()
        {
            if (!ball.gameObject.activeSelf) return;
            var p = person.HandPosition;
            p.y = Mathf.Max(p.y, BallController.Radius);
            ball.Carry(p);
        }
    }
}
