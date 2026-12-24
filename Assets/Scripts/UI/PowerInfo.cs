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
    }
}
