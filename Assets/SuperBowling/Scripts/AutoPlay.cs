using System.Collections;
using System.IO;
using UnityEngine;

namespace SuperBowling
{
    /// <summary>
    /// Unattended smoke test: "SuperBowling.exe -sbtest [folder]" throws scripted balls,
    /// plays a CPU game to the end, saves screenshots, logs "[SBTEST]" lines and quits.
    /// Does nothing in a normal launch.
    /// </summary>
    public class AutoPlay : MonoBehaviour
    {
        private GameManager game;
        private string folder;
        private int errors;

        public static void AttachIfRequested(GameManager game)
        {
            var args = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(args, "-sbtest");
            if (i < 0) return;
            var test = game.gameObject.AddComponent<AutoPlay>();
            test.game = game;
            test.folder = i + 1 < args.Length ? args[i + 1] : Application.persistentDataPath;
        }

        private IEnumerator Start()
        {
            Application.runInBackground = true;
            Application.logMessageReceived += (message, trace, type) =>
            {
                if (type == LogType.Error || type == LogType.Exception) errors++;
            };
            Directory.CreateDirectory(folder);
            int savedHighScore = PlayerPrefs.GetInt("SuperBowling.HighScore", 0);

            yield return new WaitForSeconds(1f);
            yield return Shot("1-menu");

            // Physics checks at normal speed. name, startX, aim, spin, power
            yield return Throw("gutter", 0f, 3f, 0f, 0.7f);
            yield return Throw("straight-centre", 0f, 0f, 0f, 0.75f);
            yield return Throw("right-pocket", 0f, 0.22f, 0f, 0.75f);
            yield return Throw("left-pocket", 0f, -0.22f, 0f, 0.75f);
            yield return Throw("hook-right-to-left", 0.2f, 0.45f, -0.7f, 0.65f);
            yield return Throw("slow", 0f, 0.2f, 0f, 0f);
            yield return Throw("full-power", 0f, 0.2f, 0f, 1f);

            // A whole CPU-only game exercises turns, the 10th frame and the game-over screen.
            game.HumanPlayers = 0;
            game.CpuOpponent = true;
            game.CpuSkill = 2;
            game.StartGame();
            Time.timeScale = 6f;
            float limit = Time.realtimeSinceStartup + 240f;
            bool midShot = false;
            while (game.State != GameState.GameOver && Time.realtimeSinceStartup < limit)
            {
                if (!midShot && game.Current.Score.CurrentFrame == 5 && game.State == GameState.Result)
                {
                    midShot = true;
                    yield return Shot("3-mid-game");
                }
                yield return null;
            }
            Time.timeScale = 1f;
            var score = game.Players[0].Score;
            var card = "";
            for (int f = 0; f < BowlingScore.Frames; f++) card += "[" + string.Join(" ", score.Marks(f)) + "]";
            Debug.Log($"[SBTEST] cpu game complete={score.IsComplete} total={score.Total} card={card}");
            yield return new WaitForSeconds(1f);
            yield return Shot("4-game-over");

            // The other lanes have been bowling all along; each must have thrown and scored.
            var lanes = "";
            foreach (var bot in game.Bots)
            {
                lanes += $" {bot.BallsThrown}balls/now {bot.Score.Total}/last game {bot.LastGame};";
                if (bot.BallsThrown == 0) errors++;
            }
            Debug.Log($"[SBTEST] bot lanes:{lanes}");
            game.HumanPlayers = 1;
            game.CpuOpponent = false;
            game.StartGame();
            for (int i = 0; i < 4; i++)
            {
                yield return new WaitForSeconds(2.2f);
                yield return Shot($"5-lanes-{i}");
            }

            // Front and back portraits of each bowler, taken while they all stand waiting.
            game.enabled = false;
            var view = Camera.main.transform;
            game.SetOtherLanes(false);
            game.SetOtherLanes(true);
            Time.timeScale = 0f;
            yield return new WaitForSecondsRealtime(0.2f);
            var people = FindObjectsByType<BowlerFigure>();
            System.Array.Sort(people, (a, b) => a.transform.position.x.CompareTo(b.transform.position.x));
            for (int i = 0; i < people.Length; i++)
                for (int side = 0; side < 2; side++)
                {
                    var feet = people[i].transform.position;
                    view.position = feet + new Vector3(0.6f, 1.6f, side == 0 ? 2.7f : -2.7f);
                    view.LookAt(feet + Vector3.up * 1.05f);
                    yield return Shot($"6-person-{i}-{side}");
                    yield return new WaitForSecondsRealtime(0.2f);
                }
            for (int i = 0; i < people.Length; i++)
            {
                var head = people[i].HeadPosition;
                view.position = head + new Vector3(0.18f, 0.03f, 0.6f);
                view.LookAt(head);
                yield return Shot($"7-head-{i}");
                yield return new WaitForSecondsRealtime(0.2f);
            }
            Time.timeScale = 1f;
            game.enabled = true;

            PlayerPrefs.SetInt("SuperBowling.HighScore", savedHighScore);
            PlayerPrefs.Save();
            Debug.Log($"[SBTEST] finished errors={errors}");
            Application.Quit(errors == 0 && score.IsComplete ? 0 : 1);
        }

        private IEnumerator Throw(string name, float x, float aim, float spin, float power)
        {
            game.HumanPlayers = 1;
            game.CpuOpponent = false;
            game.StartGame();
            yield return new WaitForSeconds(1f);
            Debug.Log($"[SBTEST] {name}: standing before={game.Pins.StandingCount()}");
            if (name == "right-pocket") yield return Shot("2-aiming");
            game.Bowl(x, aim, spin, power);
            float limit = Time.realtimeSinceStartup + 30f;
            bool impact = false;
            while (game.State == GameState.Rolling && Time.realtimeSinceStartup < limit)
            {
                var ball = GameObject.Find("Ball").transform.position;
                if (!impact && name == "right-pocket" && ball.z > 18.5f)
                {
                    impact = true;
                    yield return Shot("2b-impact");
                }
                yield return null;
            }
            Debug.Log($"[SBTEST] {name}: knocked={game.LastKnocked} banner={game.Banner}");

            // Watch the pinsetter after these and check it leaves the right number of pins.
            if (name != "straight-centre" && name != "right-pocket") yield break;
            int expected = game.LastKnocked == 10 ? 10 : 10 - game.LastKnocked;
            while (game.State == GameState.Result) yield return null;
            float began = Time.time;
            int frame = 0;
            float nextShot = Time.time;
            while (game.State == GameState.Setting && Time.realtimeSinceStartup < limit + 20f)
            {
                if (Time.time >= nextShot)
                {
                    nextShot = Time.time + 0.45f;
                    yield return Shot($"setter-{name}-{frame++:00}");
                }
                yield return null;
            }
            float took = Time.time - began;
            yield return new WaitForSeconds(1f);
            int left = game.Pins.StandingCount();
            if (left != expected) errors++;
            Debug.Log($"[SBTEST] {name}: pinsetter took {took:F1}s, standing={left} expected={expected}");
        }

        private IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(folder, name + ".png"));
            yield return null;
        }
    }
}
