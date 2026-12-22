using UnityEngine;

namespace SuperBowling
{
    /// <summary>Menus, scorecard and meters, laid out on a 1280 x 720 canvas and scaled to the window.</summary>
    public class Hud : MonoBehaviour
    {
        public GameManager Game;

        private GUIStyle title, banner, text, centered, small, cell, total, button;
        private static readonly Color Gold = new Color(1f, 0.83f, 0.2f);
        private static readonly Color Panel = new Color(0.04f, 0.03f, 0.1f, 0.86f);

        private void OnGUI()
        {
            if (title == null) CreateStyles();

            float scale = TouchInput.Scale;
            GUI.matrix = Matrix4x4.TRS(TouchInput.Offset, Quaternion.identity, new Vector3(scale, scale, 1f));

            if (Game.State == GameState.Menu)
            {
                DrawMenu();
                return;
            }

            DrawScorecard();
            if (Game.State == GameState.Aiming || Game.State == GameState.Charging) DrawControls();

            if (Game.State == GameState.Setting)
                Shadowed(new Rect(0, 660, 1280, 30), TouchInput.Active ? "Touch and hold to speed up" : "Hold Space to speed up", centered, Color.white);

            if (!string.IsNullOrEmpty(Game.Banner))
            {
                Shadowed(new Rect(0, 250, 1280, 110), Game.Banner, banner, Gold);
                if (!string.IsNullOrEmpty(Game.SubBanner))
                    Shadowed(new Rect(0, 355, 1280, 40), Game.SubBanner, centered, Color.white);
            }

            if (Game.State == GameState.GameOver) DrawGameOver();
            if (Game.Paused) DrawPause();
            else if (TouchInput.Active && Game.State != GameState.GameOver) TouchButton(TouchInput.Pause, "PAUSE");
        }

        private void DrawMenu()
        {
            Box(new Rect(390, 60, 500, 600), new Color(0.04f, 0.03f, 0.1f, 0.97f));
            Shadowed(new Rect(390, 80, 500, 70), "SUPER BOWLING", title, Gold);
            Shadowed(new Rect(390, 148, 500, 30), "High score: " + Game.HighScore, small, Color.white);

            float y = 185;
            if (Row(ref y, "Players", Game.HumanPlayers.ToString())) Game.HumanPlayers = Game.HumanPlayers % 4 + 1;
            if (Row(ref y, "CPU opponent", Game.CpuOpponent ? "On" : "Off")) Game.CpuOpponent = !Game.CpuOpponent;
            GUI.enabled = Game.CpuOpponent;
            string[] skills = { "Easy", "Normal", "Hard" };
            if (Row(ref y, "CPU skill", skills[Game.CpuSkill])) Game.CpuSkill = (Game.CpuSkill + 1) % 3;
            GUI.enabled = true;
            if (Row(ref y, "Bumpers", Game.Bumpers ? "On" : "Off")) Game.Bumpers = !Game.Bumpers;
            if (Row(ref y, "Ball weight", Game.BallPounds + " lb")) Game.BallPounds = Game.BallPounds >= 16 ? 8 : Game.BallPounds + 2;
            if (Row(ref y, "Other lanes", Game.OtherLanes ? "Bots" : "Empty")) Game.SetOtherLanes(!Game.OtherLanes);

            if (GUI.Button(new Rect(440, 502, 400, 56), "BOWL!", button)) Game.StartGame();
            if (GUI.Button(new Rect(540, 566, 200, 44), "Quit", button)) Quit();
            Shadowed(new Rect(390, 615, 500, 30), TouchInput.Active ? "Tap a setting to change it" : "Click a setting to change it", small, new Color(0.7f, 0.7f, 0.85f));
        }

        private bool Row(ref float y, string label, string value)
        {
            GUI.Label(new Rect(440, y, 220, 40), label, text);
            bool clicked = GUI.Button(new Rect(660, y, 180, 40), value, button);
            y += 45;
            return clicked;
        }

        private void DrawScorecard()
        {
            const float nameWidth = 150, frameWidth = 92, lastWidth = 126, totalWidth = 80, rowHeight = 54;
            float width = nameWidth + frameWidth * 9 + lastWidth + totalWidth;
            float x0 = (1280 - width) / 2f;
            float y = 10;

            for (int p = 0; p < Game.Players.Count; p++)
            {
                var player = Game.Players[p];
                var score = player.Score;
                var totals = score.RunningTotals();
                bool active = p == Game.Turn && Game.State != GameState.GameOver;

                Box(new Rect(x0, y, width, rowHeight - 3), Panel);
                if (active) Box(new Rect(x0, y, 6, rowHeight - 3), Gold);
                Shadowed(new Rect(x0 + 8, y, nameWidth - 8, rowHeight - 3), player.Name, text, active ? Gold : Color.white);

                float x = x0 + nameWidth;
                for (int f = 0; f < BowlingScore.Frames; f++)
                {
                    float w = f == 9 ? lastWidth : frameWidth;
                    bool here = active && f == score.CurrentFrame;
                    Box(new Rect(x + 1, y + 1, w - 2, rowHeight - 5), here ? new Color(0.3f, 0.22f, 0.5f, 0.9f) : new Color(1, 1, 1, 0.07f));

                    var marks = score.Marks(f);
                    float slot = w / (f == 9 ? 3f : 2f);
                    for (int m = 0; m < marks.Length; m++)
                    {
                        // A strike in frames 1-9 sits in the right-hand box, as on a paper card.
                        int column = f < 9 && marks[m] == "X" ? 1 : m;
                        GUI.Label(new Rect(x + slot * column, y + 1, slot, 22), marks[m], cell);
                    }
                    if (totals[f].HasValue) GUI.Label(new Rect(x, y + 22, w, 26), totals[f].Value.ToString(), total);
                    x += w;
                }
                Shadowed(new Rect(x, y, totalWidth, rowHeight - 3), score.Total.ToString(), total, Gold);
                y += rowHeight;
            }
        }

        private void DrawControls()
        {
            if (Game.Current.IsCpu)
            {
                Shadowed(new Rect(0, 640, 1280, 30), "CPU is lining up...", centered, Color.white);
                return;
            }

            if (TouchInput.Active)
            {
                DrawTouchControls();
                return;
            }

            Box(new Rect(20, 560, 390, 145), Panel);
            GUI.Label(new Rect(30, 566, 370, 135),
                "A / D or arrows: move\nQ / E or scroll: aim\nZ / C: curve left / right  (X: none)\nHold Space or mouse: power, release to bowl\nTab: look at pins    Esc: pause", small);

            Box(new Rect(1000, 560, 260, 145), Panel);
            Gauge(new Rect(1020, 590, 220, 14), "Aim", Game.Aim / GameManager.MaxAim);
            Gauge(new Rect(1020, 640, 220, 14), "Curve", Game.Spin);

            Box(new Rect(440, 660, 400, 30), Panel);
            float power = Game.State == GameState.Charging ? Game.Power : 0f;
            Box(new Rect(444, 664, 392 * power, 22), Color.Lerp(new Color(0.2f, 0.9f, 0.4f), new Color(1f, 0.25f, 0.15f), power));
            Shadowed(new Rect(440, 660, 400, 30), "POWER", small, Color.white);
        }

        private void DrawTouchControls()
        {
            TouchButton(TouchInput.MoveLeft, "<");
            TouchButton(TouchInput.MoveRight, ">");
            TouchButton(TouchInput.AimLeft, "<");
            TouchButton(TouchInput.AimRight, ">");
            TouchButton(TouchInput.CurveLeft, "<");
            TouchButton(TouchInput.CurveRight, ">");
            TouchButton(TouchInput.Bowl, "BOWL\nhold, then\nlet go");
            TouchButton(TouchInput.Look, "PINS");
            Shadowed(new Rect(20, 562, 210, 26), "Move", centered, Color.white);
            Shadowed(new Rect(260, 562, 210, 26), "Aim", centered, Color.white);
            Shadowed(new Rect(810, 562, 210, 26), "Curve", centered, Color.white);

            Gauge(new Rect(490, 620, 140, 14), "Aim", Game.Aim / GameManager.MaxAim);
            Gauge(new Rect(650, 620, 140, 14), "Curve", Game.Spin);
            Box(new Rect(490, 660, 300, 30), Panel);
            float power = Game.State == GameState.Charging ? Game.Power : 0f;
            Box(new Rect(494, 664, 292 * power, 22), Color.Lerp(new Color(0.2f, 0.9f, 0.4f), new Color(1f, 0.25f, 0.15f), power));
            Shadowed(new Rect(490, 660, 300, 30), "POWER", small, Color.white);
        }

        /// <summary>Only draws the button: TouchInput reads the fingers.</summary>
        private void TouchButton(Rect r, string label)
        {
            Box(r, TouchInput.Held(r) ? new Color(0.45f, 0.35f, 0.7f, 0.9f) : Panel);
            Shadowed(r, label, centered, Color.white);
        }

        private void Gauge(Rect r, string label, float value)
        {
            Shadowed(new Rect(r.x, r.y - 24, r.width, 22), label, small, Color.white);
            Box(r, new Color(1, 1, 1, 0.15f));
            Box(new Rect(r.center.x - 1, r.y - 3, 2, r.height + 6), Color.white);
            Box(new Rect(r.center.x + value * (r.width / 2f - 5) - 5, r.y - 2, 10, r.height + 4), Gold);
        }

        private void DrawGameOver()
        {
            if (GUI.Button(new Rect(420, 430, 200, 56), "Play again", button)) Game.StartGame();
            if (GUI.Button(new Rect(660, 430, 200, 56), "Main menu", button)) Game.ShowMenu();
        }

        private void DrawPause()
        {
            Box(new Rect(440, 220, 400, 300), Panel);
            Shadowed(new Rect(440, 235, 400, 60), "PAUSED", title, Gold);
            if (GUI.Button(new Rect(520, 310, 240, 52), "Resume", button)) Game.SetPaused(false);
            if (GUI.Button(new Rect(520, 375, 240, 52), "Main menu", button)) Game.ShowMenu();
            if (GUI.Button(new Rect(520, 440, 240, 52), "Quit", button)) Quit();
        }

        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private static void Box(Rect r, Color color)
        {
            var old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }

        private static void Shadowed(Rect r, string s, GUIStyle style, Color color)
        {
            var old = style.normal.textColor;
            style.normal.textColor = new Color(0, 0, 0, 0.75f);
            GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), s, style);
            style.normal.textColor = color;
            GUI.Label(r, s, style);
            style.normal.textColor = old;
        }

        private void CreateStyles()
        {
            title = Style(44, TextAnchor.MiddleCenter, FontStyle.Bold);
            banner = Style(84, TextAnchor.MiddleCenter, FontStyle.BoldAndItalic);
            text = Style(22, TextAnchor.MiddleLeft, FontStyle.Bold);
            centered = Style(22, TextAnchor.MiddleCenter, FontStyle.Bold);
            small = Style(16, TextAnchor.MiddleCenter, FontStyle.Normal);
            cell = Style(17, TextAnchor.MiddleCenter, FontStyle.Bold);
            total = Style(21, TextAnchor.MiddleCenter, FontStyle.Bold);
            button = new GUIStyle(GUI.skin.button) { fontSize = 22, fontStyle = FontStyle.Bold };
        }

        private static GUIStyle Style(int size, TextAnchor anchor, FontStyle font)
        {
            var s = new GUIStyle(GUI.skin.label) { fontSize = size, alignment = anchor, fontStyle = font, wordWrap = false };
            s.normal.textColor = Color.white;
            s.hover.textColor = Color.white;
            return s;
        }
    }
}
