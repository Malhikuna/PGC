using SpaceDorr.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SpaceDorr.UI
{
    /// <summary>
    /// Unified AAA Minimalist Sci-Fi UI Design System for Space Dorr! (No Man's Sky / Starfield style).
    /// - Generates crisp anti-aliased 9-slice chamfered panel, hairline outline, keycap pill, and radial ring sprites.
    /// - Standardizes Smoked Charcoal + Crisp Off-White + Soft Cyan Accent (+ Crimson strictly for danger).
    /// - Uses TextMeshPro geometric SDF typography (Rubik / Lato) with tracked uppercase labels and clean hierarchy.
    /// </summary>
    public static class SpaceUITheme
    {
        // Core Color Tokens (Smoked Charcoal + Crisp Off-White + Soft Cyan Accent + Danger Crimson)
        public static readonly Color GlassSurface      = new Color(0.043f, 0.059f, 0.090f, 0.80f); // #0B0F17 @ 80%
        public static readonly Color ModalSurface      = new Color(0.039f, 0.055f, 0.086f, 0.90f); // #0A0E16 @ 90%
        public static readonly Color RowSurface        = new Color(0.075f, 0.098f, 0.145f, 0.62f);
        public static readonly Color RowSelectedBg     = new Color(0.110f, 0.165f, 0.235f, 0.86f);
        public static readonly Color HairlineBorder    = new Color(0.880f, 0.930f, 1.000f, 0.14f);
        public static readonly Color HairlineActive    = new Color(0.369f, 0.839f, 0.961f, 0.82f);

        public static readonly Color InkPrimary        = new Color(0.949f, 0.965f, 0.988f, 1.00f); // #F2F6FC
        public static readonly Color InkSecondary      = new Color(0.675f, 0.745f, 0.840f, 0.82f);
        public static readonly Color InkMuted          = new Color(0.490f, 0.560f, 0.660f, 0.70f);

        public static readonly Color SoftCyan          = new Color(0.369f, 0.839f, 0.961f, 1.00f); // #5ED6F5
        public static readonly Color SoftCyanDim       = new Color(0.369f, 0.839f, 0.961f, 0.22f);
        public static readonly Color DangerCrimson     = new Color(0.949f, 0.267f, 0.267f, 1.00f); // #F24444
        public static readonly Color DangerSurface     = new Color(0.200f, 0.035f, 0.045f, 0.86f);
        public static readonly Color TrackDark         = new Color(0.060f, 0.080f, 0.120f, 0.72f);

        // Cached Procedural 9-Slice Sprites
        private static Sprite cachedChamferFill;
        private static Sprite cachedChamferOutline;
        private static Sprite cachedPillFill;
        private static Sprite cachedPillOutline;
        private static Sprite cachedPrecisionRing;
        private static Sprite cachedThinBar;

        public static Sprite ChamferFillSprite
        {
            get
            {
                if (cachedChamferFill == null)
                    cachedChamferFill = BuildChamferSprite(128, 128, 18f, 0f, false, 28);
                return cachedChamferFill;
            }
        }

        public static Sprite ChamferOutlineSprite
        {
            get
            {
                if (cachedChamferOutline == null)
                    cachedChamferOutline = BuildChamferSprite(128, 128, 18f, 2.0f, true, 28);
                return cachedChamferOutline;
            }
        }

        public static Sprite PillFillSprite
        {
            get
            {
                if (cachedPillFill == null)
                    cachedPillFill = BuildChamferSprite(96, 64, 10f, 0f, false, 18);
                return cachedPillFill;
            }
        }

        public static Sprite PillOutlineSprite
        {
            get
            {
                if (cachedPillOutline == null)
                    cachedPillOutline = BuildChamferSprite(96, 64, 10f, 2.0f, true, 18);
                return cachedPillOutline;
            }
        }

        public static Sprite PrecisionRingSprite
        {
            get
            {
                if (cachedPrecisionRing == null)
                    cachedPrecisionRing = BuildPrecisionRingSprite(256, 0.80f, 0.94f);
                return cachedPrecisionRing;
            }
        }

        public static Sprite ThinBarSprite
        {
            get
            {
                if (cachedThinBar == null)
                    cachedThinBar = BuildChamferSprite(64, 32, 6f, 0f, false, 10);
                return cachedThinBar;
            }
        }

        public static TMP_FontAsset HeaderFont
        {
            get
            {
                if (GameManager.Instance != null && GameManager.Instance.modernHeaderFont != null)
                    return GameManager.Instance.modernHeaderFont;
                return TMP_Settings.defaultFontAsset;
            }
        }

        public static TMP_FontAsset BodyFont
        {
            get
            {
                if (GameManager.Instance != null && GameManager.Instance.modernBodyFont != null)
                    return GameManager.Instance.modernBodyFont;
                return HeaderFont;
            }
        }

        /// <summary>
        /// Creates a crisp chamfered smoked-glass panel with a 1.5px hairline border overlay.
        /// </summary>
        public static GameObject CreateChamferPanel(
            Transform parent,
            string name,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 pivot,
            Vector2 anchoredPos,
            Vector2 sizeDelta,
            Color fillColor,
            Color borderColor,
            out Image fillImg,
            out Image borderImg,
            bool usePill = false)
        {
            GameObject root = new GameObject(name, typeof(RectTransform), typeof(Image));
            root.transform.SetParent(parent, false);

            RectTransform rect = root.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = sizeDelta;

            fillImg = root.GetComponent<Image>();
            fillImg.sprite = usePill ? PillFillSprite : ChamferFillSprite;
            fillImg.type = Image.Type.Sliced;
            fillImg.pixelsPerUnitMultiplier = 1f;
            fillImg.color = fillColor;

            GameObject borderObj = new GameObject("HairlineBorder", typeof(RectTransform), typeof(Image));
            borderObj.transform.SetParent(root.transform, false);
            RectTransform bRect = borderObj.GetComponent<RectTransform>();
            bRect.anchorMin = Vector2.zero;
            bRect.anchorMax = Vector2.one;
            bRect.offsetMin = Vector2.zero;
            bRect.offsetMax = Vector2.zero;

            borderImg = borderObj.GetComponent<Image>();
            borderImg.sprite = usePill ? PillOutlineSprite : ChamferOutlineSprite;
            borderImg.type = Image.Type.Sliced;
            borderImg.pixelsPerUnitMultiplier = 1f;
            borderImg.color = borderColor;
            borderImg.raycastTarget = false;

            return root;
        }

        public static TextMeshProUGUI CreateTMP(
            Transform parent,
            string name,
            string text,
            float fontSize,
            FontStyles style,
            TextAlignmentOptions align,
            Color color,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 pivot,
            Vector2 pos,
            Vector2 size,
            float charSpacing = 0f,
            bool useHeaderFont = false)
        {
            GameObject obj = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            obj.transform.SetParent(parent, false);

            RectTransform rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;

            TextMeshProUGUI tmp = obj.GetComponent<TextMeshProUGUI>();
            TMP_FontAsset font = useHeaderFont ? HeaderFont : BodyFont;
            if (font != null) tmp.font = font;
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.fontStyle = style;
            tmp.alignment = align;
            tmp.color = color;
            tmp.characterSpacing = charSpacing;
            tmp.raycastTarget = false;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Overflow;
            return tmp;
        }

        public static Image CreateHairline(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size, Color color)
        {
            GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image));
            obj.transform.SetParent(parent, false);

            RectTransform rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;

            Image img = obj.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        /// <summary>
        /// Creates a sleek Starfield / No Man's Sky floating interaction prompt: [ E ]  ACTION LABEL
        /// </summary>
        public static GameObject CreateFloatingPrompt(Transform parent, string name, string keyLabel, string actionLabel, Vector2 anchoredPos, out TextMeshProUGUI keyTmp, out TextMeshProUGUI actionTmp)
        {
            GameObject root = CreateChamferPanel(
                parent, name,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                anchoredPos, new Vector2(280f, 40f),
                GlassSurface, HairlineBorder,
                out _, out _, usePill: true
            );

            // Keycap pill on left
            CreateChamferPanel(
                root.transform, "Keycap",
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(8f, 0f), new Vector2(36f, 26f),
                SoftCyanDim, SoftCyan,
                out _, out _, usePill: true
            );

            keyTmp = CreateTMP(
                root.transform, "KeyText", keyLabel, 13f, FontStyles.Bold, TextAlignmentOptions.Center,
                SoftCyan, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(8f, 0f), new Vector2(36f, 26f), 0f, useHeaderFont: true
            );

            actionTmp = CreateTMP(
                root.transform, "ActionText", actionLabel, 12.5f, FontStyles.Bold, TextAlignmentOptions.MidlineLeft,
                InkPrimary, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(54f, 0f), new Vector2(-62f, 28f), 6f, useHeaderFont: true
            );

            return root;
        }

        /// <summary>
        /// Signed-distance procedural 9-slice sprite with crisp 45-degree chamfered top-left & bottom-right corners.
        /// </summary>
        private static Sprite BuildChamferSprite(int w, int h, float chamfer, float borderThickness, bool outlineOnly, int sliceBorder)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            Color[] pixels = new Color[w * h];
            float pad = 1.0f;

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float px = x + 0.5f;
                    float py = y + 0.5f;

                    // Distance inward from each of the 4 edges + 2 chamfered diagonals (top-left & bottom-right)
                    float dLeft = px - pad;
                    float dRight = (w - pad) - px;
                    float dBottom = py - pad;
                    float dTop = (h - pad) - py;

                    // Top-left diagonal: x + (h - y) >= chamfer
                    float dTL = ((px - pad) + ((h - pad) - py) - chamfer) * 0.70710678f;
                    // Bottom-right diagonal: (w - x) + y >= chamfer
                    float dBR = (((w - pad) - px) + (py - pad) - chamfer) * 0.70710678f;

                    float dInside = Mathf.Min(Mathf.Min(dLeft, dRight), Mathf.Min(dBottom, dTop));
                    dInside = Mathf.Min(dInside, Mathf.Min(dTL, dBR));

                    float alpha;
                    if (!outlineOnly)
                    {
                        alpha = Mathf.Clamp01(dInside + 0.5f);
                    }
                    else
                    {
                        float outer = Mathf.Clamp01(dInside + 0.5f);
                        float inner = Mathf.Clamp01((dInside - borderThickness) + 0.5f);
                        alpha = Mathf.Clamp01(outer - inner);
                    }

                    pixels[y * w + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();

            Vector4 border = new Vector4(sliceBorder, sliceBorder, sliceBorder, sliceBorder);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
        }

        private static Sprite BuildPrecisionRingSprite(int size, float innerRatio, float outerRatio)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            Color[] pixels = new Color[size * size];
            float half = size * 0.5f;
            float rIn = half * innerRatio;
            float rOut = half * outerRatio;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) - half;
                    float dy = (y + 0.5f) - half;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);

                    float aOut = Mathf.Clamp01((rOut - dist) + 0.75f);
                    float aIn = Mathf.Clamp01((dist - rIn) + 0.75f);
                    float alpha = aOut * aIn;
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
