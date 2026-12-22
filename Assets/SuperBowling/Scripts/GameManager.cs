using System.Collections.Generic;
using UnityEngine;

namespace SuperBowling
{
    public enum GameState { Menu, Aiming, Charging, Rolling, Result, Setting, GameOver }

    public class Player
    {
        public string Name;
        public bool IsCpu;
        public Color Color;
        public BowlingScore Score = new BowlingScore();
    }

    /// <summary>Creates the world and runs the turns. Starts by itself in any scene.</summary>
    public class GameManager : MonoBehaviour
    {
        public const float MaxAim = 3f;
        public const float MaxStartX = 0.42f;
        private const string HighScoreKey = "SuperBowling.HighScore";

        private static readonly Color[] BallColors =
        {
            new Color(0.08f, 0.25f, 0.9f), new Color(0.85f, 0.08f, 0.1f),
            new Color(0.05f, 0.6f, 0.2f), new Color(0.55f, 0.1f, 0.75f)
        };

        // Menu choices.
        public int HumanPlayers = 1;
        public bool CpuOpponent;
        public int CpuSkill = 1;
        public bool Bumpers;
        public bool OtherLanes { get; private set; } = true;
        public BotLane[] Bots { get; private set; }
        public int BallPounds = 14;

        public GameState State { get; private set; } = GameState.Menu;
        public bool Paused { get; private set; }
        public readonly List<Player> Players = new List<Player>();
        public int Turn { get; private set; }
        public Player Current => Players[Turn];

        public float StartX { get; private set; }
        public float Aim { get; private set; }
        public float Spin { get; private set; }
        public float Power { get; private set; }
        public string Banner { get; private set; }
        public string SubBanner { get; private set; }
        public int HighScore { get; private set; }
        public int LastKnocked { get; private set; }

        public PinSet Pins { get; private set; }

        private Alley alley;
        private Pinsetter setter;
        private BallController ball;
        private BowlingAudio sound;
        private Camera cam;
        private GameObject[] aimDots;
        private float chargeTime, rollTime, stillTime, resultTime, cpuWait;
        private float ballDoneAt;
        private bool gutterBall;
        private int standingBefore;
        private bool bowlDown, bowlTapped, pauseHeld;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            new GameObject("SuperBowling").AddComponent<GameManager>();
        }

        private void Awake()
        {
            Time.fixedDeltaTime = 1f / 240f;
            Physics.defaultSolverIterations = 14;
            Physics.defaultSolverVelocityIterations = 4;
            Physics.defaultContactOffset = 0.002f;
            Physics.bounceThreshold = 0.2f;
            Physics.sleepThreshold = 0.001f;
            QualitySettings.shadowDistance = 30f;
            QualitySettings.antiAliasing = 4;
            QualitySettings.pixelLightCount = 4;
            QualitySettings.vSyncCount = 1;
            if (Application.isMobilePlatform)
            {
                // Seven lanes is a lot for a phone: ease off the smoothing and shadows.
                QualitySettings.antiAliasing = 2;
                QualitySettings.shadowDistance = 20f;
                Application.targetFrameRate = 60;
                Screen.sleepTimeout = SleepTimeout.NeverSleep;
            }

            // Everything is built from code, so drop whatever the open scene contains.
            foreach (var other in FindObjectsByType<Camera>()) Destroy(other.gameObject);
            foreach (var other in FindObjectsByType<Light>()) Destroy(other.gameObject);

            sound = gameObject.AddComponent<BowlingAudio>();
            sound.Build();

            alley = new GameObject("Alley").AddComponent<Alley>();
            alley.Build();

            Pins = new GameObject("Pins").AddComponent<PinSet>();
            Pins.Build(sound);

            setter = new GameObject("Pinsetter").AddComponent<Pinsetter>();
            setter.Build(Pins, sound);

            ball = new GameObject("Ball").AddComponent<BallController>();
            ball.Build(sound);

            cam = new GameObject("Main Camera").AddComponent<Camera>();
            cam.tag = "MainCamera";
            cam.gameObject.AddComponent<AudioListener>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.02f, 0.01f, 0.05f);
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 80f;
            cam.fieldOfView = 46f;

            var ambient = new GameObject("Ambient audio").AddComponent<BowlingAudio>();
            ambient.Ambient = true;
            ambient.Build();

            Bots = new BotLane[Alley.SideLanes * 2];
            for (int i = 0; i < Bots.Length; i++)
            {
                int lane = i < Alley.SideLanes ? i - Alley.SideLanes : i - Alley.SideLanes + 1;
                Bots[i] = new GameObject("Bot lane " + lane).AddComponent<BotLane>();
                Bots[i].Build(lane, alley.Signs[lane + Alley.SideLanes], ambient);
            }
            SetOtherLanes(OtherLanes);

            var dot = Art.Glow(new Color(0.2f, 1f, 0.5f), 1f);
            aimDots = new GameObject[14];
            for (int i = 0; i < aimDots.Length; i++)
                aimDots[i] = Art.Ball(transform, "Aim dot", Vector3.zero, 0.028f, dot);

            HighScore = PlayerPrefs.GetInt(HighScoreKey, 0);
            gameObject.AddComponent<Hud>().Game = this;
            AutoPlay.AttachIfRequested(this);

            ShowMenu();
            SnapCamera();
        }

        public void ShowMenu()
        {
            SetPaused(false);
            State = GameState.Menu;
            Banner = SubBanner = null;
            setter.Abort();
            Pins.Rack();
            ball.SetLook(BallColors[0], BallPounds);
            ball.Hold(0f);
        }

        public void SetOtherLanes(bool on)
        {
            OtherLanes = on;
            foreach (var bot in Bots) bot.SetBowling(on);
        }

        public void StartGame()
        {
            SetPaused(false);
            Players.Clear();
            for (int i = 0; i < HumanPlayers; i++)
                Players.Add(new Player { Name = "Player " + (i + 1), Color = BallColors[i] });
            if (CpuOpponent)
                Players.Add(new Player { Name = "CPU", IsCpu = true, Color = new Color(0.9f, 0.6f, 0.05f) });

            alley.SetBumpers(Bumpers);
            Turn = 0;
            setter.Abort();
            Pins.Rack();
            BeginAiming();
        }

        public void SetPaused(bool paused)
        {
            Paused = paused;
            Time.timeScale = paused ? 0f : 1f;
            AudioListener.pause = paused;
        }

        private void BeginAiming()
        {
            State = GameState.Aiming;
            Banner = SubBanner = null;
            StartX = 0f;
            Aim = 0f;
            Spin = 0f;
            Power = 0f;
            cpuWait = 1.2f;
            ball.gameObject.SetActive(true);
            ball.SetLook(Current.Color, Current.IsCpu ? 14 : BallPounds);
            ball.Hold(StartX);
        }

        /// <summary>Throws the current ball. Power is 0 to 1.</summary>
        public void Bowl(float startX, float aim, float spin, float power)
        {
            if (State != GameState.Aiming && State != GameState.Charging) return;
            StartX = Mathf.Clamp(startX, -MaxStartX, MaxStartX);
            Aim = Mathf.Clamp(aim, -MaxAim, MaxAim);
            Spin = Mathf.Clamp(spin, -1f, 1f);
            Power = Mathf.Clamp01(power);

            standingBefore = Pins.StandingCount();
            ball.Hold(StartX);
            ball.Release(Mathf.Lerp(4.5f, 9.5f, Power), Aim, Spin);
            State = GameState.Rolling;
            rollTime = stillTime = 0f;
            ballDoneAt = -1f;
            gutterBall = false;
        }

        private void Update()
        {
            if (State != GameState.Menu && State != GameState.GameOver && Input.GetKeyDown(KeyCode.Escape))
                SetPaused(!Paused);

            bool down = TouchInput.Held(TouchInput.Bowl);
            bowlTapped = down && !bowlDown;
            bowlDown = down;
            bool pauseDown = TouchInput.Held(TouchInput.Pause);
            if (pauseDown && !pauseHeld && State != GameState.Menu && State != GameState.GameOver) SetPaused(true);
            pauseHeld = pauseDown;

            if (!Paused)
            {
                switch (State)
                {
                    case GameState.Aiming:
                        if (Current.IsCpu) UpdateCpu();
                        else UpdateAiming();
                        break;
                    case GameState.Charging: UpdateCharging(); break;
                    case GameState.Rolling: UpdateRolling(); break;
                    case GameState.Result:
                        resultTime -= Time.deltaTime;
                        if (resultTime <= 0f) ResetPins();
                        break;
                    case GameState.Setting:
                        // Hold Space or the mouse button to fast-forward.
                        setter.Speed = Input.GetKey(KeyCode.Space) || Input.GetMouseButton(0) ? 4f : 1f;
                        break;
                }
            }

            UpdateAimDots();
        }

        private void LateUpdate() => UpdateCamera();

        private void UpdateAiming()
        {
            float dt = Time.deltaTime;
            float move = Axis(KeyCode.A, KeyCode.D) + Axis(KeyCode.LeftArrow, KeyCode.RightArrow);
            move += TouchInput.Axis(TouchInput.MoveLeft, TouchInput.MoveRight);
            StartX = Mathf.Clamp(StartX + Mathf.Clamp(move, -1f, 1f) * 0.45f * dt, -MaxStartX, MaxStartX);
            Aim = Mathf.Clamp(Aim + (Axis(KeyCode.Q, KeyCode.E) + TouchInput.Axis(TouchInput.AimLeft, TouchInput.AimRight)) * 1.2f * dt
                + Input.GetAxisRaw("Mouse ScrollWheel") * 2f, -MaxAim, MaxAim);
            Spin = Mathf.Clamp(Spin + (Axis(KeyCode.Z, KeyCode.C) + TouchInput.Axis(TouchInput.CurveLeft, TouchInput.CurveRight)) * 0.9f * dt, -1f, 1f);
            if (Input.GetKeyDown(KeyCode.X)) Spin = 0f;
            ball.Hold(StartX);

            if (Input.GetKeyDown(KeyCode.Space) || (TouchInput.Active ? bowlTapped : Input.GetMouseButtonDown(0)))
            {
                State = GameState.Charging;
                chargeTime = 0f;
                Power = 0f;
            }
        }

        private void UpdateCharging()
        {
            chargeTime += Time.deltaTime;
            Power = Mathf.PingPong(chargeTime * 0.85f, 1f);
            bool held = TouchInput.Active ? bowlDown : Input.GetMouseButton(0);
            bool released = TouchInput.Active ? !bowlDown : Input.GetMouseButtonUp(0);
            if (Input.GetKeyUp(KeyCode.Space) || (released && !Input.GetKey(KeyCode.Space)))
                Bowl(StartX, Aim, Spin, Power);
            else if (!Input.GetKey(KeyCode.Space) && !held)
                State = GameState.Aiming; // the release was lost, e.g. the window lost focus
        }

        private void UpdateCpu()
        {
            cpuWait -= Time.deltaTime;
            if (cpuWait > 0f) return;

            float error = CpuSkill == 0 ? 0.75f : CpuSkill == 1 ? 0.35f : 0.1f;
            float startX = Random.Range(-0.15f, 0.15f);
            float aim = PickAim(Pins.StandingPositions(), 0f, startX, error);
            Bowl(startX, aim, 0f, Random.Range(0.6f, 0.85f));
        }

        /// <summary>Computer aim: the pocket on a full rack, otherwise the middle of what is left.</summary>
        public static float PickAim(List<Vector3> standing, float laneX, float startX, float error)
        {
            float targetX = (Random.value < 0.5f ? -1f : 1f) * 0.07f;
            float targetZ = Alley.HeadPinZ;
            if (standing.Count > 0 && standing.Count < 10)
            {
                var middle = Vector3.zero;
                foreach (var p in standing) middle += p;
                middle /= standing.Count;
                targetX = middle.x - laneX;
                targetZ = middle.z;
            }
            float aim = Mathf.Atan2(targetX - startX, targetZ) * Mathf.Rad2Deg;
            return aim + (Random.value + Random.value - 1f) * error;
        }

        private void UpdateRolling()
        {
            rollTime += Time.deltaTime;
            var p = ball.Position;

            if (!gutterBall && Mathf.Abs(p.x) > Alley.LaneHalfWidth && p.y < 0.07f && p.z < Alley.HeadPinZ - 0.4f)
            {
                gutterBall = true;
                sound.Gutter();
            }

            if (ballDoneAt < 0f && (p.z > Alley.LaneEndZ + 0.1f || p.y < -0.25f || (rollTime > 1f && ball.Speed < 0.08f) || rollTime > 12f))
                ballDoneAt = rollTime;

            if (ballDoneAt < 0f) return;

            stillTime = Pins.AllStill() ? stillTime + Time.deltaTime : 0f;
            float waited = rollTime - ballDoneAt;
            if ((waited > 1.2f && stillTime > 0.6f) || waited > 5f) FinishBall();
        }

        private void FinishBall()
        {
            sound.Roll(0f);
            int knocked = Mathf.Max(0, standingBefore - Pins.StandingCount());
            LastKnocked = knocked;

            var score = Current.Score;
            int frame = score.CurrentFrame;
            score.AddRoll(knocked);
            var marks = score.Marks(frame);
            string mark = marks[marks.Length - 1];

            SubBanner = null;
            if (mark == "X")
            {
                int streak = StrikeStreak(score);
                Banner = streak >= 4 ? streak + " IN A ROW!" : streak == 3 ? "TURKEY!" : streak == 2 ? "DOUBLE!" : "STRIKE!";
                sound.Strike();
            }
            else if (mark == "/")
            {
                Banner = "SPARE!";
                sound.Spare();
            }
            else if (knocked == 0) Banner = gutterBall ? "GUTTER BALL" : "MISS";
            else Banner = knocked + (knocked == 1 ? " PIN" : " PINS");

            if (score.IsComplete) SubBanner = Current.Name + " finishes with " + score.Total;

            State = GameState.Result;
            resultTime = 1.6f;
        }

        private static int StrikeStreak(BowlingScore score)
        {
            int streak = 0;
            for (int f = 0; f < BowlingScore.Frames; f++)
                foreach (var m in score.Marks(f))
                    streak = m == "X" ? streak + 1 : 0;
            return streak;
        }

        private bool TurnOver
        {
            get
            {
                var score = Current.Score;
                return score.IsComplete || score.Frame(score.CurrentFrame).Count == 0;
            }
        }

        private void ResetPins()
        {
            State = GameState.Setting;
            Banner = SubBanner = null;
            ball.gameObject.SetActive(false);
            // A new rack for the next turn, or after a strike or spare in the 10th.
            bool newRack = TurnOver || (Current.Score.PinsStanding == 10 && LastKnocked > 0);
            setter.Cycle(newRack, NextBall);
        }

        private void NextBall()
        {
            if (!TurnOver)
            {
                BeginAiming();
                return;
            }

            for (int i = 1; i <= Players.Count; i++)
            {
                int candidate = (Turn + i) % Players.Count;
                if (Players[candidate].Score.IsComplete) continue;
                Turn = candidate;
                BeginAiming();
                return;
            }
            EndGame();
        }

        private void EndGame()
        {
            State = GameState.GameOver;
            ball.gameObject.SetActive(true);
            ball.Hold(0f);
            var best = Players[0];
            bool tie = false;
            foreach (var p in Players)
            {
                if (p != best && p.Score.Total > best.Score.Total) { best = p; tie = false; }
                else if (p != best && p.Score.Total == best.Score.Total) tie = true;
                if (!p.IsCpu && !Bumpers && p.Score.Total > HighScore) HighScore = p.Score.Total;
            }
            PlayerPrefs.SetInt(HighScoreKey, HighScore);
            PlayerPrefs.Save();

            Banner = Players.Count == 1 ? "GAME OVER" : tie ? "IT'S A TIE!" : best.Name.ToUpperInvariant() + " WINS!";
            SubBanner = "Top score: " + best.Score.Total;
        }

        private void UpdateAimDots()
        {
            bool show = (State == GameState.Aiming || State == GameState.Charging) && !Current.IsCpu;
            var direction = Quaternion.Euler(0f, Aim, 0f) * Vector3.forward;
            for (int i = 0; i < aimDots.Length; i++)
            {
                aimDots[i].SetActive(show);
                var p = new Vector3(StartX, 0.015f, 0.15f) + direction * (0.55f * (i + 1));
                aimDots[i].transform.position = p;
            }
        }

        private void CameraTarget(out Vector3 position, out Vector3 lookAt)
        {
            if (State == GameState.Menu)
            {
                float sway = Mathf.Sin(Time.unscaledTime * 0.15f);
                position = new Vector3(sway * 1.4f, 1.5f, 13.2f);
                lookAt = new Vector3(0f, 0.3f, 18.7f);
                return;
            }

            bool peek = (Input.GetKey(KeyCode.Tab) || TouchInput.Held(TouchInput.Look)) && (State == GameState.Aiming || State == GameState.Charging);
            if (State == GameState.Aiming || State == GameState.Charging)
            {
                position = new Vector3(StartX * 0.7f, 1.6f, -3.9f);
                lookAt = new Vector3(StartX * 0.2f, 0f, 7f);
            }
            else
            {
                float z = Mathf.Min(ball.Position.z - 2.4f, 15.7f);
                position = new Vector3(ball.Position.x * 0.3f, 0.95f, Mathf.Max(-3.9f, z));
                lookAt = new Vector3(0f, 0f, Mathf.Max(9f, Mathf.Min(ball.Position.z + 4f, 18.7f)));
            }

            if (peek || State == GameState.Result || State == GameState.Setting || State == GameState.GameOver)
            {
                position = new Vector3(0f, 1.15f, 16.4f);
                lookAt = new Vector3(0f, 0.05f, 18.75f);
            }
        }

        private void SnapCamera()
        {
            CameraTarget(out var position, out var lookAt);
            cam.transform.position = position;
            cam.transform.rotation = Quaternion.LookRotation(lookAt - position);
        }

        private void UpdateCamera()
        {
            CameraTarget(out var position, out var lookAt);
            float t = 1f - Mathf.Exp(-6f * Time.unscaledDeltaTime);
            cam.transform.position = Vector3.Lerp(cam.transform.position, position, t);
            cam.transform.rotation = Quaternion.Slerp(cam.transform.rotation, Quaternion.LookRotation(lookAt - position), t);
        }

        private static float Axis(KeyCode negative, KeyCode positive)
        {
            return (Input.GetKey(positive) ? 1f : 0f) - (Input.GetKey(negative) ? 1f : 0f);
        }
    }
}
