using System;
using UnityEngine;

namespace SuperBowling
{
    /// <summary>
    /// On-screen buttons for phones and tablets. Reads the fingers directly so that several buttons
    /// can be held at once. Start the desktop game with -sbtouch to try the layout with a mouse.
    /// </summary>
    public static class TouchInput
    {
        public static readonly bool Active =
            Application.isMobilePlatform || Array.IndexOf(Environment.GetCommandLineArgs(), "-sbtouch") >= 0;

        // Places on the Hud's 1280 x 720 canvas.
        public static readonly Rect MoveLeft = new Rect(20, 590, 100, 100);
        public static readonly Rect MoveRight = new Rect(130, 590, 100, 100);
        public static readonly Rect AimLeft = new Rect(260, 590, 100, 100);
        public static readonly Rect AimRight = new Rect(370, 590, 100, 100);
        public static readonly Rect CurveLeft = new Rect(810, 590, 100, 100);
        public static readonly Rect CurveRight = new Rect(920, 590, 100, 100);
        public static readonly Rect Bowl = new Rect(1050, 510, 210, 180);
        public static readonly Rect Look = new Rect(20, 480, 100, 90);
        public static readonly Rect Pause = new Rect(1160, 340, 100, 80);

        public static float Scale => Mathf.Min(Screen.width / 1280f, Screen.height / 720f);

        public static Vector2 Offset =>
            new Vector2((Screen.width - 1280f * Scale) / 2f, (Screen.height - 720f * Scale) / 2f);

        /// <summary>Whether a finger is on the button.</summary>
        public static bool Held(Rect button)
        {
            if (!Active) return false;
            for (int i = 0; i < Input.touchCount; i++)
            {
                var touch = Input.GetTouch(i);
                if (touch.phase != TouchPhase.Ended && touch.phase != TouchPhase.Canceled && Inside(button, touch.position))
                    return true;
            }
            return !Application.isMobilePlatform && Input.GetMouseButton(0) && Inside(button, Input.mousePosition);
        }

        /// <summary>-1, 0 or 1 from a pair of buttons.</summary>
        public static float Axis(Rect negative, Rect positive) => (Held(positive) ? 1f : 0f) - (Held(negative) ? 1f : 0f);

        private static bool Inside(Rect button, Vector2 screen)
        {
            var p = (new Vector2(screen.x, Screen.height - screen.y) - Offset) / Scale;
            return button.Contains(p);
        }
    }
}
