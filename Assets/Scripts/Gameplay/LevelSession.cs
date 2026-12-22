using UnityEngine;

namespace ScrollMatching
{
    /// <summary>Runtime state of the level being played: score, goal progress, moves. No UI, no scene objects.</summary>
    public class LevelSession
    {
        public readonly LevelDefinition Def;
        public int Score, MovesUsed, ExtraMoves, ContinueCount, ItemsCleared, BigChains;
        public readonly int[] Progress;
        public readonly float StartTime;
        public float TimeLeft;
        public bool Timed { get { return Def.timeLimit > 0; } }

        public LevelSession(LevelDefinition def, int bonusMoves)
        {
            Def = def;
            ExtraMoves = bonusMoves;
            Progress = new int[def.goals.Count];
            TimeLeft = def.timeLimit;
            StartTime = Time.realtimeSinceStartup;
        }

        public int MaxMoves { get { return Def.moves + ExtraMoves; } }
        public int MovesLeft { get { return Mathf.Max(0, MaxMoves - MovesUsed); } }
        public float TimePlayed { get { return Time.realtimeSinceStartup - StartTime; } }
        public int ContinueCost { get { return EconomyConfig.ContinueCost(ContinueCount); } }

        /// <summary>0..1 combined progress over all goals.</summary>
        public float Fraction
        {
            get
            {
                float have = 0, need = 0;
                for (int i = 0; i < Def.goals.Count; i++)
                {
                    have += Mathf.Min(Progress[i], Def.goals[i].count);
                    need += Def.goals[i].count;
                }
                return need <= 0 ? 1f : have / need;
            }
        }

        public bool GoalsMet
        {
            get
            {
                for (int i = 0; i < Def.goals.Count; i++) if (Progress[i] < Def.goals[i].count) return false;
                return true;
            }
        }

        public bool OutOfMoves { get { return Timed ? TimeLeft <= 0f : MovesUsed >= MaxMoves; } }

        /// <summary>Leftover "moves" that turn into bonus blasts at the end (for timed levels: 1 per 4 seconds left).</summary>
        public int BonusUnits { get { return Timed ? Mathf.Min(8, Mathf.FloorToInt(TimeLeft / 4f)) : MovesLeft; } }

        /// <summary>Everything the rewind booster has to bring back.</summary>
        public int[] Capture()
        {
            var a = new int[5 + Progress.Length];
            a[0] = Score; a[1] = MovesUsed; a[2] = ItemsCleared; a[3] = BigChains; a[4] = Mathf.RoundToInt(TimeLeft * 10f);
            for (int i = 0; i < Progress.Length; i++) a[5 + i] = Progress[i];
            return a;
        }

        public void Restore(int[] a)
        {
            Score = a[0]; MovesUsed = a[1]; ItemsCleared = a[2]; BigChains = a[3]; TimeLeft = a[4] / 10f;
            for (int i = 0; i < Progress.Length && 5 + i < a.Length; i++) Progress[i] = a[5 + i];
        }

        /// <summary>Applies a finished chain. Returns the points it was worth.</summary>
        public int RegisterChain(int type, int len, int combo)
        {
            MovesUsed++;
            ItemsCleared += len;
            if (len >= 5) BigChains++;
            int pts = len * 10 * (len - 2) * Mathf.Max(1, combo);
            Score += pts;
            for (int i = 0; i < Def.goals.Count; i++)
            {
                var g = Def.goals[i];
                switch ((GoalKind)g.kind)
                {
                    case GoalKind.CollectType: if (type == g.type) Progress[i] += len; break;
                    case GoalKind.Score: Progress[i] = Score; break;
                    case GoalKind.BigChains: if (len >= 5) Progress[i]++; break;
                }
            }
            return pts;
        }

        /// <summary>Applies a power-up use (counts per item type that it cleared).</summary>
        public int RegisterPower(int[] counts, int total, int combo)
        {
            MovesUsed++;
            ItemsCleared += total;
            int pts = total * 15 * Mathf.Max(1, combo);
            Score += pts;
            for (int i = 0; i < Def.goals.Count; i++)
            {
                var g = Def.goals[i];
                if ((GoalKind)g.kind == GoalKind.CollectType) Progress[i] += counts[g.type];
                else if ((GoalKind)g.kind == GoalKind.Score) Progress[i] = Score;
            }
            return pts;
        }

        /// <summary>Items cleared by an in-game booster: counts for goals and score, but uses no move.</summary>
        public void RegisterTool(int[] counts, int total)
        {
            ItemsCleared += total;
            Score += total * 10;
            for (int i = 0; i < Def.goals.Count; i++)
            {
                var g = Def.goals[i];
                if ((GoalKind)g.kind == GoalKind.CollectType) Progress[i] += counts[g.type];
                else if ((GoalKind)g.kind == GoalKind.Score) Progress[i] = Score;
            }
        }

        /// <summary>Share of moves left (0..1); stars come from this.</summary>
        public float LeftFraction { get { return Timed ? Mathf.Clamp01(TimeLeft / Def.timeLimit) : 1f - (float)MovesUsed / Mathf.Max(1, MaxMoves); } }

        /// <summary>How many more moves would have had to be left over for one more star (0 at 3 stars).</summary>
        public int MovesToNextStar()
        {
            int s = Stars();
            if (s >= 3) return 0;
            float need = s == 2 ? 0.4f : 0.2f;
            if (Timed) return Mathf.Max(1, Mathf.CeilToInt((need - LeftFraction) * Def.timeLimit));
            int wantLeft = Mathf.FloorToInt(need * MaxMoves) + 1;
            return Mathf.Max(1, wantLeft - MovesLeft);
        }

        /// <summary>1-3 stars from the share of moves left.</summary>
        public int Stars()
        {
            float left = LeftFraction;
            return left > 0.4f ? 3 : left > 0.2f ? 2 : 1;
        }

        public void AddMoves(int n) { if (Timed) TimeLeft += 10f; else ExtraMoves += n; }

        /// <summary>A crate (1) or ice block (2) was broken. Does not use a move.</summary>
        public void RegisterObstacle(int kind)
        {
            Score += 40;
            var want = kind == 1 ? GoalKind.Crates : GoalKind.Ice;
            for (int i = 0; i < Def.goals.Count; i++)
            {
                if ((GoalKind)Def.goals[i].kind == want) Progress[i]++;
                else if ((GoalKind)Def.goals[i].kind == GoalKind.Score) Progress[i] = Score;
            }
        }
    }
}
