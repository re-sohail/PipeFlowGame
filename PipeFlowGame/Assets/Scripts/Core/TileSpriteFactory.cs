using System.Collections.Generic;
using UnityEngine;

namespace PipeFlow.Core
{
    /// <summary>
    /// Procedurally draws tile sprites at runtime so the game is playable
    /// before real art exists (Phase 6). Colors follow the reference mockup's
    /// nature palette: brown dirt tiles, blue water pipes, grey rocks, green
    /// bushes, a teal fountain source and a green sprout goal.
    /// </summary>
    public static class TileSpriteFactory
    {
        public const int Resolution = 128;

        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        private static readonly Color DirtColor = new Color(0.36f, 0.25f, 0.16f);
        private static readonly Color DirtEdgeColor = new Color(0.27f, 0.18f, 0.11f);
        private static readonly Color PipeColor = new Color(0.20f, 0.55f, 0.95f);
        private static readonly Color PipeGlowColor = new Color(0.55f, 0.82f, 1f);
        private static readonly Color PipeEmptyColor = new Color(0.55f, 0.42f, 0.30f);
        private static readonly Color RockColor = new Color(0.55f, 0.55f, 0.58f);
        private static readonly Color RockShadeColor = new Color(0.38f, 0.38f, 0.41f);
        private static readonly Color BushColor = new Color(0.30f, 0.55f, 0.22f);
        private static readonly Color BushShadeColor = new Color(0.20f, 0.40f, 0.15f);
        private static readonly Color FountainColor = new Color(0.15f, 0.65f, 0.75f);
        private static readonly Color SproutColor = new Color(0.35f, 0.75f, 0.30f);

        public static Sprite GetPipeSprite(PipeDir openSides, bool wet)
        {
            string key = $"pipe_{(int)openSides}_{wet}";
            if (Cache.TryGetValue(key, out var cached)) return cached;

            var tex = NewTexture();
            FillDirtBackground(tex);
            DrawPipe(tex, openSides, wet ? PipeGlowColor : PipeEmptyColor, wet);
            var sprite = ToSprite(tex);
            Cache[key] = sprite;
            return sprite;
        }

        public static Sprite GetSourceSprite()
        {
            const string key = "source";
            if (Cache.TryGetValue(key, out var cached)) return cached;

            var tex = NewTexture();
            FillDirtBackground(tex);
            DrawCircle(tex, 0.5f, 0.5f, 0.32f, FountainColor);
            DrawCircle(tex, 0.5f, 0.5f, 0.16f, PipeGlowColor);
            var sprite = ToSprite(tex);
            Cache[key] = sprite;
            return sprite;
        }

        public static Sprite GetGoalSprite(bool filled)
        {
            string key = $"goal_{filled}";
            if (Cache.TryGetValue(key, out var cached)) return cached;

            var tex = NewTexture();
            FillDirtBackground(tex);
            var sproutColor = filled ? SproutColor : new Color(0.5f, 0.5f, 0.4f);
            DrawCircle(tex, 0.5f, 0.28f, 0.14f, new Color(0.30f, 0.20f, 0.12f));
            DrawStem(tex, sproutColor);
            var sprite = ToSprite(tex);
            Cache[key] = sprite;
            return sprite;
        }

        public static Sprite GetBlockedSprite(bool bush)
        {
            string key = $"blocked_{bush}";
            if (Cache.TryGetValue(key, out var cached)) return cached;

            var tex = NewTexture();
            FillDirtBackground(tex);
            if (bush)
            {
                DrawCircle(tex, 0.5f, 0.45f, 0.34f, BushColor);
                DrawCircle(tex, 0.32f, 0.35f, 0.20f, BushShadeColor);
                DrawCircle(tex, 0.68f, 0.55f, 0.18f, BushShadeColor);
            }
            else
            {
                DrawCircle(tex, 0.5f, 0.45f, 0.34f, RockColor);
                DrawCircle(tex, 0.60f, 0.35f, 0.16f, RockShadeColor);
            }
            var sprite = ToSprite(tex);
            Cache[key] = sprite;
            return sprite;
        }

        private static Texture2D NewTexture()
        {
            return new Texture2D(Resolution, Resolution, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
        }

        private static Sprite ToSprite(Texture2D tex)
        {
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, Resolution, Resolution), new Vector2(0.5f, 0.5f), Resolution);
        }

        private static void FillDirtBackground(Texture2D tex)
        {
            for (int y = 0; y < Resolution; y++)
            {
                for (int x = 0; x < Resolution; x++)
                {
                    bool edge = x < 3 || y < 3 || x >= Resolution - 3 || y >= Resolution - 3;
                    tex.SetPixel(x, y, edge ? DirtEdgeColor : DirtColor);
                }
            }
        }

        private static void DrawPipe(Texture2D tex, PipeDir openSides, Color color, bool wet)
        {
            float half = Resolution * 0.5f;
            float thickness = Resolution * 0.22f;

            bool any = openSides != PipeDir.None;
            if (any)
            {
                DrawCircle(tex, 0.5f, 0.5f, thickness / Resolution * 0.6f, color);
            }

            if ((openSides & PipeDir.N) != 0) DrawRect(tex, half - thickness / 2, half, thickness, half, color);
            if ((openSides & PipeDir.S) != 0) DrawRect(tex, half - thickness / 2, 0, thickness, half, color);
            if ((openSides & PipeDir.E) != 0) DrawRect(tex, half, half - thickness / 2, half, thickness, color);
            if ((openSides & PipeDir.W) != 0) DrawRect(tex, 0, half - thickness / 2, half, thickness, color);
        }

        private static void DrawStem(Texture2D tex, Color color)
        {
            float half = Resolution * 0.5f;
            DrawRect(tex, half - Resolution * 0.03f, Resolution * 0.30f, Resolution * 0.06f, Resolution * 0.28f, color);
            DrawCircle(tex, 0.5f, 0.62f, 0.10f, color);
            DrawCircle(tex, 0.40f, 0.56f, 0.07f, color);
            DrawCircle(tex, 0.60f, 0.56f, 0.07f, color);
        }

        private static void DrawRect(Texture2D tex, float px, float py, float w, float h, Color color)
        {
            int x0 = Mathf.Clamp(Mathf.RoundToInt(px), 0, Resolution);
            int y0 = Mathf.Clamp(Mathf.RoundToInt(py), 0, Resolution);
            int x1 = Mathf.Clamp(Mathf.RoundToInt(px + w), 0, Resolution);
            int y1 = Mathf.Clamp(Mathf.RoundToInt(py + h), 0, Resolution);

            for (int y = y0; y < y1; y++)
                for (int x = x0; x < x1; x++)
                    tex.SetPixel(x, y, color);
        }

        private static void DrawCircle(Texture2D tex, float cxNorm, float cyNorm, float radiusNorm, Color color)
        {
            float cx = cxNorm * Resolution;
            float cy = cyNorm * Resolution;
            float r = radiusNorm * Resolution;
            int x0 = Mathf.Clamp(Mathf.FloorToInt(cx - r), 0, Resolution);
            int x1 = Mathf.Clamp(Mathf.CeilToInt(cx + r), 0, Resolution);
            int y0 = Mathf.Clamp(Mathf.FloorToInt(cy - r), 0, Resolution);
            int y1 = Mathf.Clamp(Mathf.CeilToInt(cy + r), 0, Resolution);

            for (int y = y0; y < y1; y++)
            {
                for (int x = x0; x < x1; x++)
                {
                    float dx = x + 0.5f - cx;
                    float dy = y + 0.5f - cy;
                    if (dx * dx + dy * dy <= r * r)
                        tex.SetPixel(x, y, color);
                }
            }
        }
    }
}
