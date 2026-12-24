using System;
using System.Collections.Generic;
using UnityEngine;

namespace ScrollMatching
{
    /// <summary>
    /// Everything that is explained once, before the level starts: new boosters, obstacles, goals and level types.
    /// The board waits until the cards are read. SaveData.introsSeen remembers what was shown.
    /// </summary>
    public static class Intros
    {
        /// <summary>More cards than this in a row would be a wall of text; the rest waits for the next level.</summary>
        const int MostPerLevel = 3;

        // the numbers are saved: only add at the end
        enum Id { PowerUps, BigChains, Points, WinStreak, Boss, Ice, Bonus, Crates, Timed, Ink, StrongCrates }

        static bool Seen(Id id) => (SaveSystem.Data.introsSeen & (1 << (int)id)) != 0;

        /// <summary>
        /// The cards this level still needs, already marked as seen.
        /// newTools: bitmask of boosters explained by these cards, so the bar can point at them.
        /// </summary>
        public static List<IntroCard> Take(LevelDefinition level, int granted, out int newTools)
        {
            var cards = new List<IntroCard>();
            newTools = 0;
            for (int t = 0; t < Tools.Count && cards.Count < MostPerLevel; t++)
            {
                if (!Tools.Unlocked(t) || !Tools.NeedsIntro(t)) continue;
                Tools.IntroSeen(t);
                newTools |= 1 << t;
                cards.Add(ForTool(t, (granted & (1 << t)) != 0 ? "2 for free! Tap it in the bar below." : "Tap it in the bar below to use it!"));
            }

            void Add(Id id, bool needed, Func<IntroCard> make)
            {
                if (!needed || Seen(id) || cards.Count >= MostPerLevel) return;
                SaveSystem.Data.introsSeen |= 1 << (int)id;
                SaveSystem.MarkDirty();
                cards.Add(make());
            }

            bool Goal(GoalKind kind) => level.goals.Exists(g => g.kind == (int)kind);
            var fruit = Art.Items;
            Sprite[] Three(int type) => new[] { fruit[type], fruit[type], fruit[type] };
            var check = Art.Get("UI_Icon_Check");

            Add(Id.Ice, level.iceChance > 0f, () => new IntroCard
            {
                header = "NEW OBSTACLE", title = "ICE", icon = Art.Get("IceBlock"),
                text = "Frozen items can't be linked. Match next to them to break the ice!",
                match = Three(2), obstacle = Art.Get("IceBlock"), inside = fruit[0], result = fruit[0]
            });
            Add(Id.Crates, level.crateChance > 0f, () => new IntroCard
            {
                header = "NEW OBSTACLE", title = "CRATES", icon = Art.Get("Crate"),
                text = "Match next to crates to break them. Power-ups smash them too!",
                match = Three(3), obstacle = Art.Get("Crate"), result = check
            });
            Add(Id.StrongCrates, level.crateChance > 0f && level.crateHp > 1, () => new IntroCard
            {
                header = "NEW OBSTACLE", title = "STRONG CRATES", icon = Art.Get("CrateStrong"),
                text = "Crates with metal need two hits. The first one only cracks them!",
                match = Three(4), obstacle = Art.Get("CrateStrong"), result = Art.Get("CrateCracked")
            });
            Add(Id.Ink, level.inkChance > 0f, () => new IntroCard
            {
                header = "NEW OBSTACLE", title = "INK", icon = Art.Get("InkBlob"),
                text = "Ink hides the fruit. Match beside it to wash it off!",
                match = Three(1), obstacle = Art.Get("InkBlob"), result = fruit[5]
            });
            Add(Id.Timed, level.IsTimed, () => new IntroCard
            {
                header = "NEW LEVEL TYPE", title = "RACE THE CLOCK", icon = Tools.Icon(Tools.Rewind),
                text = "Race the clock! There is no move limit this time.", help = "The clock starts when you close this card."
            });
            Add(Id.Boss, level.IsBoss, () => new IntroCard
            {
                header = "NEW LEVEL TYPE", title = "BOSS LEVEL", icon = Art.Get("UI_Node_Boss"),
                text = "Harder than the others, but winning pays extra coins!", help = "Save your boosters for these levels."
            });
            Add(Id.Bonus, level.IsBonus, () => new IntroCard
            {
                header = "NEW LEVEL TYPE", title = "BONUS LEVEL", icon = Art.Get("UI_Icon_Chest"),
                text = "Bonus level! Just score big. Double coins!", help = "Long chains score the most."
            });
            Add(Id.BigChains, Goal(GoalKind.BigChains), () => new IntroCard
            {
                header = "NEW GOAL", title = "BIG CHAINS", icon = Art.Get("UI_Icon_Chain"),
                text = "Link 5 or more items in one go. Every long chain counts as one!",
                match = new[] { fruit[2], fruit[2], fruit[2], fruit[2], fruit[2] }, result = check
            });
            Add(Id.Points, Goal(GoalKind.Score) && !level.IsBonus, () => new IntroCard
            {
                header = "NEW GOAL", title = "POINTS", icon = Art.Get("UI_Icon_Trophy"),
                text = "Reach the score before your moves run out. Any item counts!", help = "Long chains score the most."
            });
            // players who already made power-ups know them from the tip that opens at the first one
            Add(Id.PowerUps, level.number >= 4 && SaveSystem.Data.tipsSeen == 0, () => new IntroCard
            {
                header = "DID YOU KNOW?", title = "POWER-UPS", icon = Art.Powers[2],
                text = "Link 5 or more to create a power-up!",
                match = new[] { fruit[0], fruit[0], fruit[0], fruit[0], fruit[0] }, result = Art.Powers[1]
            });
            Add(Id.WinStreak, SaveSystem.Data.winStreak >= 2, () => new IntroCard
            {
                header = "NEW REWARD", title = "WIN STREAK", icon = Art.Powers[1],
                text = "Win levels in a row and you start with free power-ups on the board!", help = "Losing a level ends the streak."
            });
            return cards;
        }

        public static IntroCard ForTool(int tool, string help) => new IntroCard
        {
            header = "NEW BOOSTER", title = Tools.NameKey(tool), icon = Tools.Icon(tool), text = Tools.LongKey(tool), help = help
        };
    }
}
