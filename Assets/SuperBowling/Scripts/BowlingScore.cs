using System.Collections.Generic;

namespace SuperBowling
{
    /// <summary>Ten-pin scoring for one player. Plain C#, no Unity types.</summary>
    public class BowlingScore
    {
        public const int Frames = 10;

        private readonly List<int>[] frames = new List<int>[Frames];

        public BowlingScore()
        {
            for (int i = 0; i < Frames; i++) frames[i] = new List<int>(3);
        }

        /// <summary>Zero-based frame being bowled; 10 once the game is over.</summary>
        public int CurrentFrame { get; private set; }

        public bool IsComplete => CurrentFrame >= Frames;

        public IReadOnlyList<int> Frame(int index) => frames[index];

        /// <summary>Pins that should be on the deck for the next ball.</summary>
        public int PinsStanding
        {
            get
            {
                if (IsComplete) return 0;
                var f = frames[CurrentFrame];
                int standing = 10;
                foreach (int roll in f)
                {
                    standing -= roll;
                    if (standing == 0) standing = 10; // strike or spare in the 10th: new rack
                }
                return standing;
            }
        }

        public void AddRoll(int pins)
        {
            if (IsComplete) return;
            int max = PinsStanding;
            if (pins < 0) pins = 0;
            if (pins > max) pins = max;

            var f = frames[CurrentFrame];
            f.Add(pins);

            bool done;
            if (CurrentFrame < Frames - 1)
                done = f.Count == 2 || f[0] == 10;
            else
                done = f.Count == 3 || (f.Count == 2 && f[0] + f[1] < 10);

            if (done) CurrentFrame++;
        }

        /// <summary>Running total after each frame, or null while bonus balls are still owed.</summary>
        public int?[] RunningTotals()
        {
            var rolls = new List<int>();
            var start = new int[Frames];
            for (int i = 0; i < Frames; i++)
            {
                start[i] = rolls.Count;
                rolls.AddRange(frames[i]);
            }

            var result = new int?[Frames];
            int total = 0;
            for (int i = 0; i < Frames; i++)
            {
                var f = frames[i];
                if (i >= CurrentFrame) break;

                int s = start[i];
                int needed;
                if (i == Frames - 1) needed = f.Count;
                else if (f[0] == 10 || f[0] + f[1] == 10) needed = 3;
                else needed = 2;

                if (s + needed > rolls.Count) break;
                for (int k = 0; k < needed; k++) total += rolls[s + k];
                result[i] = total;
            }
            return result;
        }

        /// <summary>Pins counted so far, including frames whose bonus is still pending.</summary>
        public int Total
        {
            get
            {
                var totals = RunningTotals();
                int total = 0;
                int frame = 0;
                while (frame < Frames && totals[frame].HasValue) total = totals[frame++].Value;
                for (; frame < Frames; frame++)
                    foreach (int roll in frames[frame]) total += roll;
                return total;
            }
        }

        /// <summary>Scorecard symbols (X, /, -, digits) for a frame.</summary>
        public string[] Marks(int index)
        {
            var f = frames[index];
            var marks = new string[f.Count];
            int standing = 10;
            bool fresh = true;
            for (int i = 0; i < f.Count; i++)
            {
                int roll = f[i];
                if (roll == standing) marks[i] = fresh ? "X" : "/";
                else marks[i] = roll == 0 ? "-" : roll.ToString();

                standing -= roll;
                fresh = standing == 0;
                if (standing == 0) standing = 10;
            }
            return marks;
        }
    }
}
