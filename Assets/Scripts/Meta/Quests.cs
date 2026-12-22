using System;
using System.Collections.Generic;
using UnityEngine;

namespace ScrollMatching
{
    /// <summary>Three daily quests, rolled from a seeded pool each calendar day and tracked through GameEvents.</summary>
    public static class Quests
    {
        public const int BonusBoosterReward = 1;     // one Rocket for completing the full set

        class Template
        {
            public string id, textKey; public int min, max, reward;
        }

        static readonly Template[] pool =
        {
            new Template { id = "win",     textKey = "Win {0} levels",            min = 2,  max = 3,   reward = 30 },
            new Template { id = "clear",   textKey = "Clear {0} items",           min = 50, max = 100, reward = 25 },
            new Template { id = "big",     textKey = "Make {0} chains of 5+",     min = 2,  max = 4,   reward = 35 },
            new Template { id = "use",     textKey = "Use {0} power-ups",         min = 1,  max = 3,   reward = 30 },
            new Template { id = "make",    textKey = "Create {0} power-ups",      min = 1,  max = 3,   reward = 30 },
            new Template { id = "stars",   textKey = "Earn {0} stars",            min = 3,  max = 6,   reward = 40 },
        };

        public static event Action Changed;

        static SaveData D { get { return SaveSystem.Data; } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ClearListeners() { Changed = null; }

        public static void Init()
        {
            GameEvents.LevelWon += (l, s, m) => Progress("win", 1);
            GameEvents.ItemsCleared += n => Progress("clear", n);
            GameEvents.ChainMade += len => { if (len >= 5) Progress("big", 1); };
            GameEvents.PowerUsed += k => Progress("use", 1);
            GameEvents.PowerCreated += k => Progress("make", 1);
            GameEvents.StarsEarned += n => Progress("stars", n);
            RollIfNewDay();
        }

        static string Today { get { return DateTime.Now.ToString("yyyyMMdd"); } }

        public static List<QuestState> Current
        {
            get { RollIfNewDay(); return D.quests; }
        }

        public static void RollIfNewDay()
        {
            if (D.questDay == Today && D.quests.Count == 3) return;
            D.questDay = Today;
            D.questBonusClaimed = false;
            D.quests.Clear();
            var rnd = new System.Random(int.Parse(Today));
            var idx = new List<int>();
            for (int i = 0; i < pool.Length; i++) idx.Add(i);
            for (int i = 0; i < 3; i++)
            {
                int k = rnd.Next(idx.Count);
                var t = pool[idx[k]]; idx.RemoveAt(k);
                D.quests.Add(new QuestState { id = t.id, target = rnd.Next(t.min, t.max + 1), reward = t.reward });
            }
            SaveSystem.MarkDirty();
            Changed?.Invoke();
        }

        static void Progress(string id, int n)
        {
            RollIfNewDay();
            bool any = false;
            foreach (var q in D.quests)
                if (q.id == id && q.progress < q.target) { q.progress = Mathf.Min(q.target, q.progress + n); any = true; }
            if (any) { SaveSystem.MarkDirty(); Changed?.Invoke(); }
        }

        public static string TextFor(QuestState q)
        {
            foreach (var t in pool) if (t.id == q.id) return Loc.F(t.textKey, q.target);
            return q.id;
        }

        public static bool IsComplete(QuestState q) { return q.progress >= q.target; }

        public static bool Claim(QuestState q)
        {
            if (q.claimed || !IsComplete(q)) return false;
            q.claimed = true;
            Economy.AddCoins(q.reward, "quest");
            SaveSystem.MarkDirty();
            Changed?.Invoke();
            return true;
        }

        public static bool AllClaimed
        {
            get { foreach (var q in D.quests) if (!q.claimed) return false; return D.quests.Count > 0; }
        }

        public static bool CanClaimBonus { get { return AllClaimed && !D.questBonusClaimed; } }
        public static bool BonusClaimed { get { return D.questBonusClaimed; } }

        public static bool ClaimBonus()
        {
            if (!CanClaimBonus) return false;
            D.questBonusClaimed = true;
            Boosters.Add(BoosterType.Rocket, BonusBoosterReward);
            SaveSystem.MarkDirty();
            Changed?.Invoke();
            return true;
        }

        public static int ClaimableCount
        {
            get
            {
                int c = 0;
                foreach (var q in Current) if (IsComplete(q) && !q.claimed) c++;
                if (CanClaimBonus) c++;
                return c;
            }
        }

        public static TimeSpan TimeToReset { get { return DateTime.Today.AddDays(1) - DateTime.Now; } }
    }
}
