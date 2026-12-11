using UnityEngine;

namespace ScrollMatching
{
    public static class Util
    {
        /// <summary>"bg_r0" -> "BgR0": the original asset names are snake_case, the project files are PascalCase.</summary>
        public static string Pascal(string name)
        {
            var sb = new System.Text.StringBuilder(name.Length);
            bool up = true;
            foreach (char ch in name)
            {
                if (ch == '_' || ch == ' ') { up = true; continue; }
                sb.Append(up ? char.ToUpperInvariant(ch) : ch);
                up = false;
            }
            return sb.ToString();
        }

        static Sprite rounded, square;

        static Sprite glowSprite, ringSprite, discSprite;

        /// <summary>Anti-aliased white disc (tint it). Used for map nodes, dots and avatars.</summary>
        public static Sprite Disc()
        {
            if (discSprite) return discSprite;
            const int S = 128;
            var t = new Texture2D(S, S, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            var px = new Color[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(S / 2f, S / 2f));
                    px[y * S + x] = new Color(1, 1, 1, Mathf.Clamp01(S / 2f - 1f - d));
                }
            t.SetPixels(px); t.Apply();
            discSprite = Sprite.Create(t, new Rect(0, 0, S, S), new Vector2(.5f, .5f), 128);
            return discSprite;
        }

        /// <summary>Soft radial glow (white, alpha falls off to the edge).</summary>
        public static Sprite Glow()
        {
            if (glowSprite) return glowSprite;
            const int S = 128;
            var t = new Texture2D(S, S, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            var px = new Color[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(S / 2f, S / 2f)) / (S / 2f);
                    float a = Mathf.Clamp01(1f - d); a = a * a * (3f - 2f * a);
                    px[y * S + x] = new Color(1, 1, 1, a);
                }
            t.SetPixels(px); t.Apply();
            glowSprite = Sprite.Create(t, new Rect(0, 0, S, S), new Vector2(.5f, .5f), 128);
            return glowSprite;
        }

        /// <summary>Thin soft ring for shockwaves.</summary>
        public static Sprite Ring()
        {
            if (ringSprite) return ringSprite;
            const int S = 256;
            var t = new Texture2D(S, S, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            var px = new Color[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(S / 2f, S / 2f)) / (S / 2f);
                    float a = Mathf.Clamp01(1f - Mathf.Abs(d - 0.86f) / 0.12f);
                    a = a * a * (3f - 2f * a);
                    px[y * S + x] = new Color(1, 1, 1, a);
                }
            t.SetPixels(px); t.Apply();
            ringSprite = Sprite.Create(t, new Rect(0, 0, S, S), new Vector2(.5f, .5f), 256);
            return ringSprite;
        }

        static Sprite outlineSprite;

        /// <summary>9-sliceable rounded rectangle OUTLINE only (transparent inside) - used for the board frame.</summary>
        public static Sprite RoundedOutline()
        {
            if (outlineSprite) return outlineSprite;
            const int S = 96, R = 30, T = 9;
            var t = new Texture2D(S, S, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            var px = new Color[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float dx = Mathf.Max(R - x - 0.5f, x + 0.5f - (S - R), 0);
                    float dy = Mathf.Max(R - y - 0.5f, y + 0.5f - (S - R), 0);
                    float dist = R - Mathf.Sqrt(dx * dx + dy * dy);                // distance inside from the rounded edge
                    if (dx == 0 && dy == 0) dist = Mathf.Min(Mathf.Min(x + 0.5f, S - x - 0.5f), Mathf.Min(y + 0.5f, S - y - 0.5f));
                    float a = Mathf.Clamp01(dist + 0.5f) * Mathf.Clamp01(T - dist + 0.5f);
                    px[y * S + x] = new Color(1, 1, 1, a);
                }
            t.SetPixels(px); t.Apply();
            outlineSprite = Sprite.Create(t, new Rect(0, 0, S, S), new Vector2(.5f, .5f), 64, 0, SpriteMeshType.FullRect, new Vector4(R + 2, R + 2, R + 2, R + 2));
            return outlineSprite;
        }

        /// <summary>White 9-sliceable rounded rectangle.</summary>
        public static Sprite Rounded()
        {
            if (rounded) return rounded;
            const int S = 64, R = 22;
            var t = new Texture2D(S, S, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            var px = new Color[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float dx = Mathf.Max(R - x - 0.5f, x + 0.5f - (S - R), 0);
                    float dy = Mathf.Max(R - y - 0.5f, y + 0.5f - (S - R), 0);
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    px[y * S + x] = new Color(1, 1, 1, Mathf.Clamp01(R - d + 0.5f));
                }
            t.SetPixels(px); t.Apply();
            rounded = Sprite.Create(t, new Rect(0, 0, S, S), new Vector2(.5f, .5f), 64, 0, SpriteMeshType.FullRect, new Vector4(R, R, R, R));
            return rounded;
        }

        public static Sprite Square()
        {
            if (square) return square;
            var t = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            var px = new Color[16]; for (int i = 0; i < 16; i++) px[i] = Color.white;
            t.SetPixels(px); t.Apply();
            square = Sprite.Create(t, new Rect(0, 0, 4, 4), new Vector2(.5f, .5f), 4);
            return square;
        }

        /// <summary>Fallback colored circle if an icon file is missing.</summary>
        public static Sprite Circle(Color c)
        {
            const int S = 128;
            var t = new Texture2D(S, S, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            var px = new Color[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(S / 2f, S / 2f));
                    float a = Mathf.Clamp01(S / 2f - 4 - d);
                    px[y * S + x] = new Color(c.r, c.g, c.b, a);
                }
            t.SetPixels(px); t.Apply();
            return Sprite.Create(t, new Rect(0, 0, S, S), new Vector2(.5f, .5f), 128);
        }
    }
}
