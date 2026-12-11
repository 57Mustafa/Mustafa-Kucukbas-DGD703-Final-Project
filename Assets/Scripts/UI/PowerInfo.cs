namespace ScrollMatching
{
    /// <summary>Names and explanations of the four power-ups (index 1..4). Used by the guide and the power-up tip.</summary>
    public static class PowerInfo
    {
        public static readonly string[] Title = { "", "ROCKET", "BOMB", "PROPELLER", "LIGHT BALL" };
        public static readonly string[] How = { "", "Link 5 items", "Link 6 items", "Link 7 or 8 items", "Link 9 or more items" };
        public static readonly string[] Desc =
        {
            "", "Clears its whole row\nand column", "Blasts everything\naround it",
            "Flies to 7 items your\ngoal still needs", "Zaps every item of one\ncolor (your goal first!)"
        };

        /// <summary>Short level hints shown under the HUD on the levels that introduce something new (null = no hint).</summary>
        public static string HintFor(int level)
        {
            switch (level)
            {
                case 1: return "Hold and drag across 3 matching items!";
                case 4: return "Link 5 or more to create a power-up!";
                case 11: return "Frozen items can't be linked. Match next to them to break the ice!";
                case 12: return "Bonus level! Just score big. Double coins!";
                case 16: return "Match next to crates to break them. Power-ups smash them too!";
                case 21: return "Race the clock! There is no move limit this time.";
                case 26: return "Ink hides the fruit. Match next to it to wash the ink off!";
                default: return null;
            }
        }
    }
}
