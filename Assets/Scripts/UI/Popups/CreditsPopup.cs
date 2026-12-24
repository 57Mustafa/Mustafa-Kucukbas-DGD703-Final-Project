using UnityEngine;
using UnityEngine.UI;

namespace ScrollMatching
{
    /// <summary>Third-party credits and licences (reached from the Credits button of the options).</summary>
    public class CreditsPopup
    {
        public readonly Popup P;

        // heading, lines. One label per section: a single long outlined text would have too many vertices to draw.
        static readonly string[,] Sections =
        {
            { "GAME", "Mustafa Küçükbaş" },
            { "SOUND & MUSIC", "Music: Cozy Puzzle by MintoDog\nSounds: Kenney, rubberduck, artisticdude,\nVersilian Studios (all CC0)" },
            { "FONT", "Lilita One - Copyright (c) 2011 Juan Montoreano\nSIL Open Font License 1.1" },
            { "ART", "Made with ComfyUI and Stable Diffusion XL\n(CreativeML Open RAIL++-M License)\nSevo and the app icon: ChatGPT (OpenAI)" },
            { "ENGINE", "Made with Unity\nTweens: DOTween by Demigiant" },
        };

        public CreditsPopup()
        {
            P = new Popup("Credits", new Vector2(940, 1560)) { TapOutsideCloses = true };
            var c = P.Card;
            Ui.Label(c, "CREDITS", 96, Ui.Gold, Ui.C, new Vector2(0, 650), new Vector2(820, 120));
            float y = 545f;
            for (int i = 0; i < Sections.GetLength(0); i++)
            {
                string body = Sections[i, 1];
                float h = 46f * body.Split('\n').Length;
                Ui.Label(c, Sections[i, 0], 44, Ui.Gold, Ui.C, new Vector2(0, y - 28f), new Vector2(820, 56));
                Ui.Label(c, body, 34, Color.white, Ui.C, new Vector2(0, y - 60f - h / 2f), new Vector2(860, h));
                y -= 60f + h + 30f;
            }
            Ui.Close(c, "CLOSE", new Vector2(0, -620), P.Hide);
        }
    }
}
