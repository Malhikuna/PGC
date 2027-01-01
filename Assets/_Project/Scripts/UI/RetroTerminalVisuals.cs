using System.Collections.Generic;
using UnityEngine;

namespace SpaceDorr.UI
{
    /// <summary>
    /// Palet warna Semiotic Retro-Alien, loader ikon PNG (Resources/UI/TerminalIcons),
    /// sprite prosedural CRT (scanline, vignette, badge bulat, outline fokus),
    /// dan generator micro-SFX retro untuk Management Console diegetic.
    /// </summary>
    public static class RetroTerminalVisuals
    {
        // Palet Semiotic Retro-Alien (selaras dengan ManagementTerminal & aset 3D fasilitas)
        public static readonly Color CrtGlass         = new Color(0.031f, 0.051f, 0.071f, 0.99f); // #080D12
        public static readonly Color RailSurface      = new Color(0.051f, 0.082f, 0.114f, 0.98f); // #0D151D
        public static readonly Color TileSurface      = new Color(0.067f, 0.110f, 0.149f, 0.94f); // #111C26
        public static readonly Color TileSurfaceHover = new Color(0.090f, 0.149f, 0.204f, 0.96f); // #172634
        public static readonly Color DividerLine      = new Color(0.141f, 0.231f, 0.290f, 0.72f); // #243B4A

        public static readonly Color CreamInk         = new Color(0.937f, 0.914f, 0.855f, 1.00f); // #EFE9DA
        public static readonly Color MutedInk         = new Color(0.478f, 0.584f, 0.651f, 0.90f); // #7A95A6
        public static readonly Color DarkInk          = new Color(0.031f, 0.051f, 0.071f, 1.00f); // #080D12

        public static readonly Color Teal             = new Color(0.165f, 0.784f, 0.784f, 1.00f); // #2AC8C8
        public static readonly Color TealDim          = new Color(0.165f, 0.784f, 0.784f, 0.22f);
        public static readonly Color Amber            = new Color(0.961f, 0.651f, 0.137f, 1.00f); // #F5A623
        public static readonly Color AmberDim         = new Color(0.961f, 0.651f, 0.137f, 0.22f);
        public static readonly Color Coral            = new Color(0.922f, 0.278f, 0.251f, 1.00f); // #EB4740
        public static readonly Color CoralDim         = new Color(0.922f, 0.278f, 0.251f, 0.22f);
        public static readonly Color MintGreen        = new Color(0.306f, 0.910f, 0.608f, 1.00f); // #4EE89B
        public static readonly Color UnlitSeg         = new Color(0.086f, 0.145f, 0.192f, 0.82f);

        private static Sprite s_scanlineSprite;
        private static Sprite s_vignetteSprite;
        private static Sprite s_roundedBadgeSprite;
        private static Sprite s_roundedOutlineSprite;
        private static readonly Dictionary<string, Sprite> s_iconCache = new Dictionary<string, Sprite>();

        private static AudioSource s_sfxSource;
        private static AudioClip s_bootClip;
        private static AudioClip s_closeClip;
        private static AudioClip s_tabClip;
        private static AudioClip s_confirmClip;
        private static AudioClip s_tickClip;
        private static AudioClip s_deniedClip;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticAssets()
        {
            s_scanlineSprite = null;
            s_vignetteSprite = null;
            s_roundedBadgeSprite = null;
            s_roundedOutlineSprite = null;
            s_iconCache.Clear();
            s_sfxSource = null;
            s_bootClip = null;
            s_closeClip = null;
            s_tabClip = null;
            s_confirmClip = null;
            s_tickClip = null;
            s_deniedClip = null;
        }

        /// <summary>
        /// Memuat ikon PNG dari Resources/UI/TerminalIcons/{iconName} secara otomatis
        /// (dengan fallback Texture2D -&gt; Sprite.Create jika tekstur belum di-set sebagai Sprite).
        /// </summary>
        public static Sprite GetIcon(string iconName)
        {
            if (string.IsNullOrEmpty(iconName)) return null;

            if (s_iconCache.TryGetValue(iconName, out Sprite cached) && cached != null)
            {
                return cached;
            }

            string path = $"UI/TerminalIcons/{iconName}";
            Sprite sprite = Resources.Load<Sprite>(path);
            if (sprite == null)
            {
                Texture2D tex = Resources.Load<Texture2D>(path);
                if (tex != null)
                {
                    Vector4 border = iconName == "icon_badge_sq" ? new Vector4(16f, 16f, 16f, 16f) : Vector4.zero;
                    sprite = Sprite.Create(
                        tex,
                        new Rect(0f, 0f, tex.width, tex.height),
                        new Vector2(0.5f, 0.5f),
                        100f,
                        0,
                        SpriteMeshType.FullRect,
                        border);
                }
            }

            if (sprite != null)
            {
                s_iconCache[iconName] = sprite;
            }
            return sprite;
        }

        public static Sprite RoundedBadgeSprite
        {
            get
            {
                if (s_roundedBadgeSprite == null)
                {
                    Sprite loaded = GetIcon("icon_badge_sq");
                    s_roundedBadgeSprite = loaded != null ? loaded : BuildRoundedRectSprite(64, 14f, 0f, true);
                }
                return s_roundedBadgeSprite;
            }
        }

        public static Sprite RoundedOutlineSprite
        {
            get
            {
                if (s_roundedOutlineSprite == null)
                {
                    s_roundedOutlineSprite = BuildRoundedRectSprite(64, 14f, 3.5f, false);
                }
                return s_roundedOutlineSprite;
            }
        }

        public static Sprite ScanlineSprite
        {
            get
            {
                if (s_scanlineSprite == null) s_scanlineSprite = BuildScanlineSprite();
                return s_scanlineSprite;
            }
        }

        public static Sprite VignetteSprite
        {
            get
            {
                if (s_vignetteSprite == null) s_vignetteSprite = BuildVignetteSprite();
                return s_vignetteSprite;
            }
        }

        public static void PlayBoot()
        {
            if (s_bootClip == null) s_bootClip = SynthesizeSweep(420f, 1080f, 0.16f, 0.24f, true);
            PlayClip(s_bootClip, 0.22f);
        }

        public static void PlayClose()
        {
            if (s_closeClip == null) s_closeClip = SynthesizeSweep(760f, 290f, 0.12f, 0.22f, false);
            PlayClip(s_closeClip, 0.18f);
        }

        public static void PlayTabSwitch()
        {
            if (s_tabClip == null) s_tabClip = SynthesizeBeep(660f, 0.045f, 0.20f, 880f);
            PlayClip(s_tabClip, 0.18f);
        }

        public static void PlayConfirm()
        {
            if (s_confirmClip == null) s_confirmClip = SynthesizeBeep(740f, 0.075f, 0.22f, 1120f);
            PlayClip(s_confirmClip, 0.22f);
        }

        public static void PlayTick()
        {
            if (s_tickClip == null) s_tickClip = SynthesizeBeep(520f, 0.025f, 0.14f, 520f);
            PlayClip(s_tickClip, 0.14f);
        }

        public static void PlayDenied()
        {
            if (s_deniedClip == null) s_deniedClip = SynthesizeSweep(240f, 165f, 0.11f, 0.26f, true);
            PlayClip(s_deniedClip, 0.20f);
        }

        private static void PlayClip(AudioClip clip, float volume)
        {
            if (!Application.isPlaying || clip == null) return;
            EnsureAudioSource();
            if (s_sfxSource != null) s_sfxSource.PlayOneShot(clip, volume);
        }

        private static void EnsureAudioSource()
        {
            if (s_sfxSource != null) return;
            GameObject obj = new GameObject("RetroTerminalAudioSource");
            Object.DontDestroyOnLoad(obj);
            s_sfxSource = obj.AddComponent<AudioSource>();
            s_sfxSource.playOnAwake = false;
            s_sfxSource.loop = false;
            s_sfxSource.spatialBlend = 0f;
            s_sfxSource.ignoreListenerPause = true;
        }

        private static AudioClip SynthesizeBeep(float startFreq, float duration, float peakGain, float endFreq)
        {
            const int sampleRate = 22050;
            int samples = Mathf.Max(64, Mathf.RoundToInt(sampleRate * duration));
            float[] data = new float[samples];
            float phase = 0f;

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / samples;
                float freq = Mathf.Lerp(startFreq, endFreq, t);
                phase += (2f * Mathf.PI * freq) / sampleRate;
                float wave = Mathf.Sin(phase) * 0.72f + (Mathf.Sin(phase) >= 0f ? 1f : -1f) * 0.28f;
                float env = Mathf.Clamp01(t / 0.08f) * Mathf.Clamp01((1f - t) / 0.35f);
                data[i] = wave * env * peakGain;
            }

            AudioClip clip = AudioClip.Create($"CRT_Beep_{startFreq:0}", samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip SynthesizeSweep(float startFreq, float endFreq, float duration, float peakGain, bool stepHarmonic)
        {
            const int sampleRate = 22050;
            int samples = Mathf.Max(128, Mathf.RoundToInt(sampleRate * duration));
            float[] data = new float[samples];
            float phase = 0f;

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / samples;
                float freq = Mathf.Lerp(startFreq, endFreq, t * t);
                if (stepHarmonic && t > 0.55f) freq *= 1.18f;
                phase += (2f * Mathf.PI * freq) / sampleRate;
                float wave = Mathf.Sin(phase) * 0.65f + (Mathf.Sin(phase * 2f) * 0.20f) + (Mathf.Sin(phase) >= 0f ? 1f : -1f) * 0.15f;
                float env = Mathf.Clamp01(t / 0.05f) * Mathf.Clamp01((1f - t) / 0.30f);
                data[i] = wave * env * peakGain;
            }

            AudioClip clip = AudioClip.Create($"CRT_Sweep_{startFreq:0}_{endFreq:0}", samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static Sprite BuildRoundedRectSprite(int size, float radius, float strokeWidth, bool filled)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.hideFlags = HideFlags.HideAndDontSave;

            float half = (size - 2f) * 0.5f;
            float center = (size - 1f) * 0.5f;
            Color[] pixels = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Abs(x - center) - (half - radius);
                    float dy = Mathf.Abs(y - center) - (half - radius);
                    float sd = Mathf.Sqrt(Mathf.Max(dx, 0f) * Mathf.Max(dx, 0f) + Mathf.Max(dy, 0f) * Mathf.Max(dy, 0f))
                               + Mathf.Min(Mathf.Max(dx, dy), 0f) - radius;

                    float alpha;
                    if (filled)
                    {
                        alpha = Mathf.Clamp01(0.5f - sd);
                    }
                    else
                    {
                        float dOutline = Mathf.Abs(sd + strokeWidth * 0.5f) - strokeWidth * 0.5f;
                        alpha = Mathf.Clamp01(0.5f - dOutline);
                    }
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            float b = Mathf.Ceil(radius + 2f);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
        }

        private static Sprite BuildScanlineSprite()
        {
            const int w = 4;
            const int h = 8;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.hideFlags = HideFlags.HideAndDontSave;

            Color[] pixels = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                bool darkRow = (y % 4 == 0);
                Color c = darkRow ? new Color(0f, 0.01f, 0.02f, 0.16f) : new Color(0f, 0f, 0f, 0f);
                for (int x = 0; x < w; x++) pixels[y * w + x] = c;
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite BuildVignetteSprite()
        {
            const int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.hideFlags = HideFlags.HideAndDontSave;

            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                float ny = (y / (float)(size - 1)) * 2f - 1f;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x / (float)(size - 1)) * 2f - 1f;
                    float dist = Mathf.Sqrt(nx * nx * 0.85f + ny * ny * 0.95f);
                    float alpha = Mathf.SmoothStep(0.68f, 1.40f, dist) * 0.55f;
                    pixels[y * size + x] = new Color(0.005f, 0.012f, 0.020f, alpha);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
