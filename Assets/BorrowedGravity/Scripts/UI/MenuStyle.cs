using System.Collections.Generic;
using UnityEngine;

namespace BorrowGravity
{
    /// <summary>
    /// Shared styling for the cutout buttons, frosted panels and status cards.
    /// </summary>
    public static class MenuStyle
    {
        public const float W80 = 0.8f, W50 = 0.5f, W25 = 0.25f, W12 = 0.12f;

        /// <summary>Strength of the soft text shadow (raise it where text sits over the busy game view).</summary>
        public static float ShadowAlpha = 0.35f;

        static readonly Dictionary<long, float> charWidths = new Dictionary<long, float>();

        public static Color White(float a = 1f) => new Color(1f, 1f, 1f, a);

        /// <summary>Rectangle outline (radius 0) or rounded outline / pill (radius &gt; 0). stroke 0 = filled.</summary>
        public static void Box(Rect r, float alpha, float stroke = 1f, float radius = 0f)
        {
            if (alpha <= 0f || Event.current.type != EventType.Repaint) return;
            GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, White(alpha), stroke, radius);
        }

        public static readonly Color Teal = new Color(0.32f, 0.79f, 0.83f);   // --cyan #51c7d3
        public static readonly Color Amber = Hex(0xeca54f);
        public static readonly Color Ink = Hex(0xf5f8f6), Muted = Hex(0xbdcfdb), Kicker = Hex(0x9ce4ea), Focus = Hex(0x8df2fa);
        static Texture2D orbital, panelTex;

        static Color Hex(int rgb, float a = 1f) => new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, a);

        public static bool HasOrbitalArt => OrbitalArt != null;
        static Texture2D OrbitalArt => orbital != null ? orbital : orbital = Resources.Load<Texture2D>("UIOrbital");

        /// <summary>The menu backdrop: the orbital art (cover, anchored 68% across) under the design's two dark gradients.</summary>
        public static void OrbitBackdrop(Rect rect)
        {
            if (Event.current.type != EventType.Repaint || !HasOrbitalArt) return;
            float imageAspect = (float)orbital.width / orbital.height;
            float viewAspect = rect.width / rect.height;
            float u = Mathf.Min(1f, viewAspect / imageAspect), v = Mathf.Min(1f, imageAspect / viewAspect);
            GUI.DrawTextureWithTexCoords(rect, orbital, new Rect((1f - u) * 0.68f, (1f - v) * 0.5f, u, v));
            // linear-gradient(90deg, #050e218c, #081b2e48 30%, transparent 56%), linear-gradient(0deg, #07101d72, transparent 29%)
            if (shadeH == null) shadeH = Gradient(256, 1, x => x < 0.3f ? Color.Lerp(Hex(0x050e21, 0.55f), Hex(0x081b2e, 0.28f), x / 0.3f)
                                                         : x < 0.56f ? Color.Lerp(Hex(0x081b2e, 0.28f), Hex(0x081b2e, 0f), (x - 0.3f) / 0.26f) : Hex(0x081b2e, 0f));
            if (shadeV == null) shadeV = Gradient(1, 256, y => y > 0.71f ? Color.Lerp(Hex(0x07101d, 0f), Hex(0x07101d, 0.45f), (y - 0.71f) / 0.29f) : Hex(0x07101d, 0f));
            GUI.DrawTexture(rect, shadeH);
            GUI.DrawTexture(rect, shadeV);
        }
        static Texture2D shadeH, shadeV;

        static RenderTexture blurred;
        /// <summary>The orbital art, heavily blurred (dialog backdrop-filter: blur).</summary>
        public static void BlurredBackdrop(Rect rect)
        {
            if (Event.current.type != EventType.Repaint || !HasOrbitalArt) return;
            if (blurred == null)
            {
                var mid = RenderTexture.GetTemporary(96, 54, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
                blurred = new RenderTexture(64, 36, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear) { filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
                var keepActive = RenderTexture.active;
                Graphics.Blit(orbital, mid);
                Graphics.Blit(mid, blurred);
                RenderTexture.active = keepActive;
                RenderTexture.ReleaseTemporary(mid);
            }
            float imageAspect = (float)orbital.width / orbital.height, viewAspect = rect.width / rect.height;
            float u = Mathf.Min(1f, viewAspect / imageAspect), v = Mathf.Min(1f, imageAspect / viewAspect);
            GUI.DrawTextureWithTexCoords(rect, blurred, new Rect((1f - u) * 0.68f, (1f - v) * 0.5f, u, v));
        }

        /// <summary>Dims everything behind a dialog (the design's ::backdrop #05101d9c).</summary>
        public static void Backdrop(Rect screen) => UIKit.Fill(screen, Hex(0x05101d, 0.61f));

        /// <summary>Dialog card: 150deg gradient #213d55 -> #0d2032, a solid 5 px ledge (#071425) and a soft drop shadow.</summary>
        public static void Panel(Rect rect, bool pause = false)
        {
            if (Event.current.type != EventType.Repaint) return;
            for (int i = 1; i <= 6; i++)
                UIKit.Fill(new Rect(rect.x - i * 2f, rect.y + i * 2.5f, rect.width + i * 4f, rect.height + i * 2.5f), Hex(0x040c16, 0.06f));
            UIKit.Fill(new Rect(rect.x, rect.y + 5f, rect.width, rect.height), Hex(0x071425));
            if (panelTex == null)
                panelTex = Gradient2D(128, 128, 150f, t => Color.Lerp(Hex(0x213d55), Hex(0x0d2032), Mathf.Clamp01(t / 0.82f)));
            GUI.DrawTexture(rect, panelTex);
        }

        // ---------- the cut-stone buttons, drawn exactly like the CSS clip-path tiles ----------

        // polygon points in percent of the box, from the design (--cut-a .. --cut-d and the primary shape)
        static readonly float[][] Shapes =
        {
            new float[] { 8,7, 43,0, 96,10, 99,46, 95,91, 67,96, 7,100, 0,58 },
            new float[] { 5,4, 53,7, 89,0, 97,13, 100,78, 86,99, 49,94, 4,91, 0,32 },
            new float[] { 7,4, 43,0, 100,14, 96,57, 88,94, 68,100, 6,91, 1,66, 4,42, 0,28 },
            new float[] { 6,7, 12,12, 30,3, 77,5, 95,14, 100,61, 94,80, 97,90, 67,99, 25,95, 11,89, 2,73, 0,43 },
            new float[] { 6,12, 32,3, 85,6, 96,13, 100,40, 96,69, 99,76, 93,95, 10,100, 0,63 },
            new float[] { 2,0, 97,1, 100,15, 99,90, 94,100, 1,98, 0,80, 0,15 },
        };

        public enum Palette { Blue, Primary, Locked, Cyan, Hud, Badge }
        // tile, light, shadow
        static readonly Color[][] Palettes =
        {
            new[] { Hex(0x28516a), Hex(0x82a9be), Hex(0x142b3c) },
            new[] { Hex(0x93541f), Hex(0xeca54f), Hex(0x4b2915) },
            new[] { Hex(0x354d61), Hex(0x7290a3), Hex(0x1a2c3a) },
            new[] { Hex(0x1d636f), Hex(0x6fdae1), Hex(0x123845) },
            new[] { Hex(0x17334b), Hex(0x17334b), Hex(0x17334b) },
            new[] { Hex(0x355b77), Hex(0x355b77), Hex(0x355b77) },
        };

        static readonly Dictionary<long, Texture2D> tileCache = new Dictionary<long, Texture2D>();

        /// <summary>
        /// One button tile. cut 0..3 = the design's --cut-a..d; primary uses the amber palette and its own shape
        /// (pass shapeOverride to keep a cut); lit = hover/focus brightness; muted = locked palette; bright = cyan (pressed).
        /// </summary>
        public static void Tile(Rect rect, int cut = 0, bool primary = false, bool lit = false, bool muted = false, bool bright = false, int shapeOverride = -1)
        {
            if (Event.current.type != EventType.Repaint) return;
            var pal = primary ? Palette.Primary : muted ? Palette.Locked : bright ? Palette.Cyan : Palette.Blue;
            int shape = shapeOverride >= 0 ? shapeOverride : primary ? 4 : ((cut % 4) + 4) % 4;
            var tex = TileTexture(shape, pal, rect.width * UIKit.Scale, rect.height * UIKit.Scale, lit);
            GUI.DrawTexture(rect, tex);
        }

        static Texture2D TileTexture(int shape, Palette pal, float pw, float ph, bool lit)
        {
            int w = Mathf.Clamp(Mathf.RoundToInt(pw), 8, 1024), h = Mathf.Clamp(Mathf.RoundToInt(ph), 8, 512);
            long key = ((long)shape << 40) | ((long)pal << 36) | ((long)(lit ? 1 : 0) << 34) | ((long)w << 16) | (long)h;
            if (tileCache.TryGetValue(key, out var cached) && cached != null) return cached;
            if (tileCache.Count > 400) { foreach (var t in tileCache.Values) if (t != null) Object.Destroy(t); tileCache.Clear(); }

            var c = Palettes[(int)pal];
            Color tile = c[0], light = c[1], shadow = c[2];
            float px = Mathf.Max(1f, UIKit.Scale);              // one CSS pixel in texture pixels (approx.)
            bool flat = pal == Palette.Hud || pal == Palette.Badge;
            float bodyH = flat ? h : h - 5f * px, shadowH = flat ? h : h - 1f * px;
            var poly = Shapes[shape];
            var pixels = new Color[w * h];
            // 164deg sheen: direction (sin, -cos) in a y-down space
            float dx = Mathf.Sin(164f * Mathf.Deg2Rad), dy = -Mathf.Cos(164f * Mathf.Deg2Rad);
            float len = Mathf.Abs(w * dx) + Mathf.Abs(bodyH * dy);
            const int S = 3;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int inBody = 0, inShadow = 0;
                    for (int sy = 0; sy < S; sy++)
                    for (int sx = 0; sx < S; sx++)
                    {
                        float fx = x + (sx + 0.5f) / S, fy = y + (sy + 0.5f) / S;
                        if (fy < bodyH && Inside(poly, fx / w * 100f, fy / bodyH * 100f)) inBody++;
                        if (fy < shadowH && Inside(poly, fx / w * 100f, fy / shadowH * 100f)) inShadow++;
                    }
                    float aBody = inBody / (float)(S * S), aShadow = inShadow / (float)(S * S);
                    Color col = shadow;
                    if (aBody > 0f)
                    {
                        float t = (y + 0.5f) / bodyH;
                        Color body = t < 0.05f ? light : t < 0.12f ? Color.Lerp(light, tile, (t - 0.05f) / 0.07f) : tile;
                        if (t >= 0.82f && !flat) body = Color.Lerp(body, Hex(0x071523), 53f / 255f);
                        float p = ((x - w * 0.5f) * dx + (y - bodyH * 0.5f) * dy) / len + 0.5f;
                        float sheen = flat ? 0f : Mathf.Clamp01(1f - p / 0.52f) * (0x22 / 255f);
                        body = Color.Lerp(body, Hex(0xe4f9ff), sheen);
                        col = Color.Lerp(shadow, body, aShadow > 0f ? aBody / Mathf.Max(aShadow, aBody) : 1f);
                    }
                    if (lit) col = new Color(Mathf.Min(1f, col.r * 1.16f), Mathf.Min(1f, col.g * 1.16f), Mathf.Min(1f, col.b * 1.16f));
                    col.a = Mathf.Max(aBody, aShadow) * (pal == Palette.Hud ? 0.93f : 1f);
                    pixels[(h - 1 - y) * w + x] = col;
                }
            }
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
            tex.SetPixels(pixels);
            tex.Apply(false, true);
            tileCache[key] = tex;
            return tex;
        }

        static bool Inside(float[] poly, float x, float y)
        {
            bool inside = false;
            int n = poly.Length / 2;
            for (int i = 0, j = n - 1; i < n; j = i++)
            {
                float xi = poly[i * 2], yi = poly[i * 2 + 1], xj = poly[j * 2], yj = poly[j * 2 + 1];
                if ((yi > y) != (yj > y) && x < (xj - xi) * (y - yi) / (yj - yi) + xi) inside = !inside;
            }
            return inside;
        }

        static Texture2D Gradient(int w, int h, System.Func<float, Color> f)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                tex.SetPixel(x, h - 1 - y, w > 1 ? f((x + 0.5f) / w) : f((y + 0.5f) / h));
            tex.Apply();
            return tex;
        }

        static Texture2D Gradient2D(int w, int h, float cssAngle, System.Func<float, Color> f)
        {
            float dx = Mathf.Sin(cssAngle * Mathf.Deg2Rad), dy = -Mathf.Cos(cssAngle * Mathf.Deg2Rad);
            float len = Mathf.Abs(dx) + Mathf.Abs(dy);
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float u = (x + 0.5f) / w - 0.5f, v = (y + 0.5f) / h - 0.5f;
                tex.SetPixel(x, h - 1 - y, f((u * dx + v * dy) / len + 0.5f));
            }
            tex.Apply();
            return tex;
        }

        /// <summary>The square-ish player letter badge (#355b77, cut-b).</summary>
        public static void Badge(Rect r)
        {
            if (Event.current.type != EventType.Repaint) return;
            GUI.DrawTexture(r, TileTexture(1, Palette.Badge, r.width * UIKit.Scale, r.height * UIKit.Scale, false));
        }

        /// <summary>Dialog heading: heavy uppercase, tight tracking, 3 px hard shadow.</summary>
        public static void DialogTitle(Rect r, string text, int size, TextAnchor align = TextAnchor.MiddleCenter)
        {
            float keep = ShadowAlpha;
            ShadowAlpha = 0f;
            Text(new Rect(r.x, r.y + 3f, r.width, r.height), text, UIKit.Face.Display, size, new Color(0.03f, 0.09f, 0.15f), -0.035f, align);
            Text(r, text, UIKit.Face.Display, size, Ink, -0.035f, align);
            ShadowAlpha = keep;
        }

        /// <summary>The focus ring: 2 px #8df2fa outline, 4 px outside the element.</summary>
        public static void FocusRing(Rect r)
        {
            if (Event.current.type != EventType.Repaint) return;
            GUI.DrawTexture(new Rect(r.x - 5f, r.y - 5f, r.width + 10f, r.height + 10f), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, Focus, 2f, 0f);
        }

        /// <summary>HUD plate: flat #17334b at 93% with the design's chipped-corner outline.</summary>
        public static void Glass(Rect r, float radius = 0f, float alpha = 0.4f)
        {
            if (Event.current.type != EventType.Repaint) return;
            GUI.DrawTexture(r, TileTexture(5, Palette.Hud, r.width * UIKit.Scale, r.height * UIKit.Scale, false));
        }

        public static void Progress(Rect rect, float fraction)
        {
            Shape(rect, Hex(0x091c2c, 0.95f), rect.height * 0.5f);
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, Hex(0x6e8796, 0.8f), 1f, rect.height * 0.5f);
            rect.width *= Mathf.Clamp01(fraction);
            if (rect.width > 0f) Shape(rect, Hex(0x53c9d3), Mathf.Min(rect.height, rect.width) * 0.5f);
        }

        public static void Line(float x, float y, float w, float alpha, float h = 1f) => UIKit.Fill(new Rect(x, y, w, h), White(alpha));

        public static void DashedLine(float x0, float x1, float y, float alpha)
        {
            for (float x = x0; x < x1; x += 7f) Line(x, y, Mathf.Min(4f, x1 - x), alpha);
        }

        /// <summary>Corner brackets top-left and bottom-right, like the active row in the design.</summary>
        public static void Brackets(Rect r, float len = 12f, float t = 2f, float alpha = 1f)
        {
            var c = White(alpha);
            UIKit.Fill(new Rect(r.x - 2f, r.y - 2f, len, t), c);
            UIKit.Fill(new Rect(r.x - 2f, r.y - 2f, t, len), c);
            UIKit.Fill(new Rect(r.xMax + 2f - len, r.yMax + 2f - t, len, t), c);
            UIKit.Fill(new Rect(r.xMax + 2f - t, r.yMax + 2f - len, t, len), c);
        }

        static Color tint = Color.white;
        static GUIStyle Font(UIKit.Face face, int size, float alpha) =>
            UIKit.Style(face, size, new Color(tint.r, tint.g, tint.b, tint.a * alpha), TextAnchor.UpperLeft);

        /// <summary>Text in a given colour (kickers #9ce4ea, body #bdcfdb ...), otherwise like <see cref="Text"/>.</summary>
        public static void Text(Rect r, string text, UIKit.Face face, int size, Color color, float spacingEm = 0f,
            TextAnchor align = TextAnchor.MiddleCenter, float yOffset = 0f)
        {
            var keep = tint;
            tint = color;
            Text(r, text, face, size, 1f, spacingEm, align, yOffset);
            tint = keep;
        }

        /// <summary>Width of text with extra letter spacing (em = fraction of the font size).</summary>
        public static float Measure(string text, UIKit.Face face, int size, float spacingEm)
        {
            if (string.IsNullOrEmpty(text)) return 0f;
            var st = Font(face, size, 1f);
            if (spacingEm == 0f) return st.CalcSize(new GUIContent(text)).x;
            float w = 0f, gap = spacingEm * size;
            foreach (char ch in text)
            {
                long key = ((long)face << 40) | ((long)size << 24) | ch;
                if (!charWidths.TryGetValue(key, out float cw))
                {
                    cw = ch == ' ' ? st.CalcSize(new GUIContent("a a")).x - st.CalcSize(new GUIContent("aa")).x : st.CalcSize(new GUIContent(ch.ToString())).x;
                    charWidths[key] = cw;
                }
                w += cw + gap;
            }
            return w - gap;
        }

        /// <summary>Letter-spaced text inside r, aligned left / centre / right and vertically centred.</summary>
        public static void Text(Rect r, string text, UIKit.Face face, int size, float alpha, float spacingEm = 0f,
            TextAnchor align = TextAnchor.MiddleCenter, float yOffset = 0f)
        {
            if (string.IsNullOrEmpty(text) || alpha <= 0f) return;
            float total = Measure(text, face, size, spacingEm);
            float x = align == TextAnchor.MiddleLeft || align == TextAnchor.UpperLeft ? r.x
                    : align == TextAnchor.MiddleRight || align == TextAnchor.UpperRight ? r.xMax - total
                    : r.center.x - total * 0.5f;
            float lineH = size * 1.35f;
            float y = (align == TextAnchor.UpperLeft || align == TextAnchor.UpperCenter || align == TextAnchor.UpperRight ? r.y : r.center.y - lineH * 0.5f) + yOffset;
            var st = Font(face, size, alpha);
            var shadow = UIKit.Style(face, size, new Color(0f, 0f, 0f, ShadowAlpha * alpha), TextAnchor.UpperLeft);
            if (spacingEm == 0f)
            {
                UIKit.Label(new Rect(x + 1f, y + 1.5f, total + 4f, lineH), text, shadow);
                UIKit.Label(new Rect(x, y, total + 4f, lineH), text, st);
                return;
            }
            float gap = spacingEm * size;
            foreach (char ch in text)
            {
                long key = ((long)face << 40) | ((long)size << 24) | ch;
                charWidths.TryGetValue(key, out float cw);
                string s = ch.ToString();
                UIKit.Label(new Rect(x + 1f, y + 1.5f, cw + 4f, lineH), s, shadow);
                UIKit.Label(new Rect(x, y, cw + 4f, lineH), s, st);
                x += cw + gap;
            }
        }

        /// <summary>Wrapped paragraph text (no letter spacing).</summary>
        public static void Paragraph(Rect r, string text, UIKit.Face face, int size, float alpha, TextAnchor align = TextAnchor.UpperCenter)
        {
            var st = UIKit.Style(face, size, White(alpha), align, true);
            UIKit.Label(r, text, st);
        }

        static void Shape(Rect r, Color c, float radius = 0f)
        {
            if (Event.current.type != EventType.Repaint) return;
            GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, c, 0f, radius);
        }

        /// <summary>
        /// The little astronaut mascot (white suit, dark visor, cyan details) waving a glowing light-stick.
        /// feet = bottom-centre point in reference pixels; about 250 px tall at scale 1.
        /// </summary>
        public static void Astronaut(Vector2 feet, float scale)
        {
            if (Event.current.type != EventType.Repaint) return;
            Color white = new Color(0.95f, 0.95f, 0.96f), shade = new Color(0.82f, 0.83f, 0.86f), grey = new Color(0.36f, 0.37f, 0.4f);
            Color visor = new Color(0.1f, 0.1f, 0.12f), cyan = new Color(0.36f, 0.88f, 1f);
            Rect R(float x, float y, float w, float h) => new Rect(feet.x + x * scale, feet.y + y * scale, w * scale, h * scale);
            float t = Time.unscaledTime;

            // legs with cyan stripes
            Shape(R(-38, -64, 34, 64), white, 6f * scale);
            Shape(R(4, -64, 34, 64), shade, 6f * scale);
            Shape(R(-38, -14, 34, 5), cyan);
            Shape(R(4, -14, 34, 5), cyan);
            // backpack, body (lit left, shaded right), shoulder band, chest panel
            Shape(R(30, -178, 44, 96), grey, 10f * scale);
            Shape(R(-58, -156, 116, 100), white, 18f * scale);
            Shape(R(2, -156, 56, 100), shade, 18f * scale);
            Shape(R(-40, -152, 80, 9), new Color(0.72f, 0.73f, 0.76f), 4f * scale);
            Shape(R(-24, -116, 48, 24), visor, 6f * scale);
            Shape(R(-17, -108, 9, 9), cyan, 4.5f * scale);
            Shape(R(-4, -107, 20, 3), white);
            Shape(R(-4, -101, 14, 3), white);
            // right arm + glove
            Shape(R(50, -142, 20, 46), shade, 9f * scale);
            Shape(R(54, -104, 18, 18), cyan, 4f * scale);
            // helmet with visor and a glint
            Shape(R(-62, -270, 124, 124), white, 62f * scale);
            Shape(R(2, -268, 58, 118), new Color(shade.r, shade.g, shade.b, 0.55f), 50f * scale);
            Shape(R(-44, -238, 88, 54), visor, 24f * scale);
            Shape(R(-30, -230, 22, 8), new Color(1f, 1f, 1f, 0.18f), 4f * scale);

            // left arm raised with the light-stick, waving around the shoulder
            var keep = GUI.matrix;
            float wave = Mathf.Sin(t * 2.6f) * 9f;
            GUIUtility.RotateAroundPivot(wave, new Vector2(feet.x - 52f * scale, feet.y - 140f * scale) * UIKit.Scale);
            Shape(R(-74, -142, 22, 44), white, 9f * scale);
            float glowPulse = 0.25f + 0.1f * Mathf.Sin(t * 5f);
            Shape(R(-86, -262, 26, 134), new Color(cyan.r, cyan.g, cyan.b, glowPulse), 13f * scale);
            Shape(R(-78, -256, 10, 122), cyan, 5f * scale);
            Shape(R(-76, -252, 4, 110), new Color(1f, 1f, 1f, 0.7f), 2f * scale);
            Shape(R(-82, -132, 22, 20), cyan, 5f * scale);
            GUI.matrix = keep;
        }

        /// <summary>A ring of small dots, lit clockwise from the top for 'fraction' (cooldowns, timers) — white only.</summary>
        public static void Arc(Vector2 center, float radius, float fraction, float alpha = 1f, int segments = 44, float dot = 3.4f)
        {
            if (Event.current.type != EventType.Repaint) return;
            int lit = Mathf.RoundToInt(Mathf.Clamp01(fraction) * segments);
            for (int i = 0; i < segments; i++)
            {
                float a = (i / (float)segments) * Mathf.PI * 2f;
                var c = center + new Vector2(Mathf.Sin(a), -Mathf.Cos(a)) * radius;
                float d = i < lit ? dot : dot * 0.6f;
                GUI.DrawTexture(new Rect(c.x - d * 0.5f, c.y - d * 0.5f, d, d), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f,
                    White(i < lit ? alpha : alpha * 0.25f), 0f, d * 0.5f);
            }
        }

        /// <summary>A keycap: rounded outline with the key's label (the &lt;kbd&gt; look).</summary>
        public static float Key(float x, float centerY, string label)
        {
            float w = Mathf.Max(24f, Measure(label, UIKit.Face.Heavy, 11, 0f) + 14f);
            var r = new Rect(x, centerY - 10f, w, 20f);
            Box(r, W50, 1f, 4f);
            Text(r, label, UIKit.Face.Heavy, 11, 1f);
            return w;
        }

        public static bool Click(Rect r)
        {
            var e = Event.current;
            if (e.type != EventType.MouseDown || e.button != 0 || !r.Contains(e.mousePosition)) return false;
            e.Use();
            return true;
        }

        public static bool Button(Rect r, string label, bool focused = false, int cut = 0,
            bool primary = false, bool bright = false, bool enabled = true, int size = 16, string sub = null, int shape = -1)
        {
            bool hover = enabled && r.Contains(Event.current.mousePosition);
            // hover lifts the tile 2 px and brightens it; disabled tiles fade to 53%
            var tileRect = hover ? new Rect(r.x, r.y - 2f, r.width, r.height) : r;
            var old = GUI.color;
            if (!enabled) GUI.color = new Color(1f, 1f, 1f, 0.53f);
            Tile(tileRect, cut, primary, hover, false, bright, shape);
            float top = sub == null ? -2.5f : -9f;
            float keep = ShadowAlpha;
            ShadowAlpha = 0.78f;
            Text(tileRect, label.ToUpperInvariant(), UIKit.Face.Display, size, 1f, 0.015f, yOffset: top);
            if (sub != null)
                Text(new Rect(tileRect.x, tileRect.y, tileRect.width, tileRect.height), sub, UIKit.Face.Heavy, 12, 0.95f, yOffset: 9f);
            ShadowAlpha = keep;
            GUI.color = old;
            if (focused && enabled) FocusRing(r);
            return enabled && Click(r);
        }
    }
}
