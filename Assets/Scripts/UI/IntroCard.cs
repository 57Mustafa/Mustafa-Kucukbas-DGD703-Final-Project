using UnityEngine;

namespace ScrollMatching
{
    /// <summary>What one explanation card says. The texts are keys of the Loc table.</summary>
    public class IntroCard
    {
        public string header, title, text, help;
        public Sprite icon;
        /// <summary>Optional picture row "these items next to this = that". Null when the text is enough.</summary>
        public Sprite[] match;
        public Sprite obstacle, result;
        /// <summary>The fruit that shows through the obstacle (ice), or null.</summary>
        public Sprite inside;
    }
}
