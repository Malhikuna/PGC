using UnityEngine;

namespace SpaceDorr.Combat
{
    /// <summary>
    /// Generator tekstur 2D prosedural untuk VFX ledakan, laser, scorch mark, dan overdrive.
    /// </summary>
    public static partial class SpaceshipVFXTextures
    {
        private static float Hash2D(int x, int y)
        {
            int n = x * 374761393 + y * 668265263;
            n = (n ^ (n >> 13)) * 1274126177;
            return ((n ^ (n >> 16)) & 0x7FFFFFFF) / 2147483647f;
        }

        private static float ValueNoise(float x, float y)
        {
            int ix = Mathf.FloorToInt(x);
            int iy = Mathf.FloorToInt(y);
            float fx = x - ix;
            float fy = y - iy;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);

            float a = Hash2D(ix, iy);
            float b = Hash2D(ix + 1, iy);
            float c = Hash2D(ix, iy + 1);
            float d = Hash2D(ix + 1, iy + 1);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }

        private static Texture2D CreateBlankTex(string name)
        {
            Texture2D tex = new Texture2D(k_TexSize, k_TexSize, TextureFormat.RGBA32, mipChain: false);
            tex.name = name;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            return tex;
        }

        private static Texture2D GenerateSoftCloudTexture()
        {
            Texture2D tex = CreateBlankTex("VFX_SoftCloud");
            Color[] pixels = new Color[k_TexSize * k_TexSize];
            Vector2[] lobes = new Vector2[]
            {
                new Vector2(0.0f, 0.0f),
                new Vector2(0.18f, 0.12f),
                new Vector2(-0.19f, 0.10f),
                new Vector2(0.12f, -0.18f),
                new Vector2(-0.14f, -0.16f)
            };
            float[] lobeRadii = new float[] { 0.42f, 0.28f, 0.29f, 0.26f, 0.27f };

            for (int y = 0; y < k_TexSize; y++)
            {
                float vy = (y / (float)(k_TexSize - 1)) * 2f - 1f;
                for (int x = 0; x < k_TexSize; x++)
                {
                    float vx = (x / (float)(k_TexSize - 1)) * 2f - 1f;
                    Vector2 p = new Vector2(vx, vy);

                    float lobeField = 0f;
                    for (int i = 0; i < lobes.Length; i++)
                    {
                        float d = Vector2.Distance(p, lobes[i]) / lobeRadii[i];
                        lobeField = Mathf.Max(lobeField, Mathf.Clamp01(1f - d * d));
                    }

                    float n1 = ValueNoise(vx * 2.2f + 11.3f, vy * 2.2f + 7.7f);
                    float n2 = ValueNoise(vx * 4.1f + 23.1f, vy * 4.1f + 19.2f);
                    float fbm = n1 * 0.72f + n2 * 0.28f;

                    float distEdge = Mathf.Clamp01(1f - p.magnitude);
                    float edgeMask = Mathf.SmoothStep(0.10f, 0.36f, distEdge);
                    float alpha = Mathf.SmoothStep(0.18f, 0.42f, (lobeField * 0.92f + fbm * 0.24f) * edgeMask);
                    float shade = Mathf.Clamp01(0.86f + fbm * 0.14f);
                    float rgb = alpha > 0.002f ? shade : 0f;
                    pixels[y * k_TexSize + x] = new Color(rgb, rgb, rgb, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return tex;
        }

        private static Texture2D GenerateHollowRingTexture()
        {
            Texture2D tex = CreateBlankTex("VFX_HollowRing");
            Color[] pixels = new Color[k_TexSize * k_TexSize];

            for (int y = 0; y < k_TexSize; y++)
            {
                float vy = (y / (float)(k_TexSize - 1)) * 2f - 1f;
                for (int x = 0; x < k_TexSize; x++)
                {
                    float vx = (x / (float)(k_TexSize - 1)) * 2f - 1f;
                    float r = Mathf.Sqrt(vx * vx + vy * vy);

                    float d = r - 0.72f;
                    float sharp = Mathf.Exp(-(d * d) / (2f * 0.048f * 0.048f));
                    float innerTail = (r < 0.72f) ? Mathf.Exp(-((0.72f - r) * (0.72f - r)) / (2f * 0.12f * 0.12f)) * 0.42f : 0f;
                    float edgeMask = 1f - Mathf.SmoothStep(0.78f, 0.90f, r);
                    float alpha = Mathf.Clamp01((sharp + innerTail) * edgeMask);
                    if (alpha <= 0.002f) alpha = 0f;
                    float rgb = alpha > 0.002f ? 1f : 0f;
                    pixels[y * k_TexSize + x] = new Color(rgb, rgb, rgb, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return tex;
        }

        private static Texture2D GenerateStarFlareTexture()
        {
            Texture2D tex = CreateBlankTex("VFX_StarFlare");
            Color[] pixels = new Color[k_TexSize * k_TexSize];

            for (int y = 0; y < k_TexSize; y++)
            {
                float vy = (y / (float)(k_TexSize - 1)) * 2f - 1f;
                for (int x = 0; x < k_TexSize; x++)
                {
                    float vx = (x / (float)(k_TexSize - 1)) * 2f - 1f;
                    float r = Mathf.Sqrt(vx * vx + vy * vy);

                    float core = Mathf.Exp(-(r * r) / (2f * 0.13f * 0.13f));
                    float halo = Mathf.Exp(-(r * r) / (2f * 0.30f * 0.30f)) * 0.38f;

                    float rayH = Mathf.Exp(-Mathf.Abs(vy) * 18f) * Mathf.Exp(-Mathf.Abs(vx) * 2.4f);
                    float rayV = Mathf.Exp(-Mathf.Abs(vx) * 18f) * Mathf.Exp(-Mathf.Abs(vy) * 2.4f);

                    float d1 = (vx + vy) * 0.7071f;
                    float d2 = (vx - vy) * 0.7071f;
                    float rayD1 = Mathf.Exp(-Mathf.Abs(d1) * 22f) * Mathf.Exp(-Mathf.Abs(d2) * 3.8f) * 0.65f;
                    float rayD2 = Mathf.Exp(-Mathf.Abs(d2) * 22f) * Mathf.Exp(-Mathf.Abs(d1) * 3.8f) * 0.65f;

                    float edgeMask = 1f - Mathf.SmoothStep(0.72f, 0.90f, r);
                    float alpha = Mathf.Clamp01((core + halo + rayH + rayV + rayD1 + rayD2) * edgeMask);
                    if (alpha <= 0.002f) alpha = 0f;
                    float rgb = alpha > 0.002f ? 1f : 0f;
                    pixels[y * k_TexSize + x] = new Color(rgb, rgb, rgb, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return tex;
        }

        private static Texture2D GenerateStreakTexture()
        {
            Texture2D tex = CreateBlankTex("VFX_Streak");
            Color[] pixels = new Color[k_TexSize * k_TexSize];

            for (int y = 0; y < k_TexSize; y++)
            {
                float vy = (y / (float)(k_TexSize - 1)) * 2f - 1f;
                for (int x = 0; x < k_TexSize; x++)
                {
                    float vx = (x / (float)(k_TexSize - 1)) * 2f - 1f;

                    float along = Mathf.Exp(-(vx * vx) / (2f * 0.46f * 0.46f));
                    float across = Mathf.Exp(-(vy * vy) / (2f * 0.13f * 0.13f));
                    float core = Mathf.Exp(-(vy * vy) / (2f * 0.055f * 0.055f)) * 0.75f;
                    float endMaskX = 1f - Mathf.SmoothStep(0.72f, 0.90f, Mathf.Abs(vx));
                    float endMaskY = 1f - Mathf.SmoothStep(0.72f, 0.90f, Mathf.Abs(vy));
                    float alpha = Mathf.Clamp01(along * (across + core) * endMaskX * endMaskY);
                    if (alpha <= 0.002f) alpha = 0f;
                    float rgb = alpha > 0.002f ? 1f : 0f;
                    pixels[y * k_TexSize + x] = new Color(rgb, rgb, rgb, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return tex;
        }

        private static Texture2D GenerateLaserBeamTexture()
        {
            Texture2D tex = CreateBlankTex("VFX_LaserBeam");
            Color[] pixels = new Color[k_TexSize * k_TexSize];

            for (int y = 0; y < k_TexSize; y++)
            {
                float vy = (y / (float)(k_TexSize - 1)) * 2f - 1f;
                float core = Mathf.Exp(-(vy * vy) / (2f * 0.09f * 0.09f));
                float glow = Mathf.Exp(-(vy * vy) / (2f * 0.28f * 0.28f)) * 0.65f;
                float edgeY = 1f - Mathf.SmoothStep(0.78f, 0.95f, Mathf.Abs(vy));
                float profileY = Mathf.Clamp01((core + glow) * edgeY);

                for (int x = 0; x < k_TexSize; x++)
                {
                    float vx = (x / (float)(k_TexSize - 1)) * 2f - 1f;
                    float endCapX = 1f - Mathf.SmoothStep(0.94f, 1.0f, Mathf.Abs(vx));
                    float alpha = profileY * endCapX;
                    if (alpha <= 0.002f) alpha = 0f;
                    float rgb = alpha > 0.002f ? 1f : 0f;
                    pixels[y * k_TexSize + x] = new Color(rgb, rgb, rgb, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return tex;
        }

        private static Texture2D GenerateScorchCharTexture()
        {
            Texture2D tex = CreateBlankTex("VFX_ScorchChar");
            Color[] pixels = new Color[k_TexSize * k_TexSize];

            for (int y = 0; y < k_TexSize; y++)
            {
                float vy = (y / (float)(k_TexSize - 1)) * 2f - 1f;
                for (int x = 0; x < k_TexSize; x++)
                {
                    float vx = (x / (float)(k_TexSize - 1)) * 2f - 1f;
                    float r = Mathf.Sqrt(vx * vx + vy * vy);
                    float n1 = ValueNoise(vx * 3.8f + 5.1f, vy * 3.8f + 8.3f);
                    float n2 = ValueNoise(vx * 7.5f + 13.7f, vy * 7.5f + 3.9f);
                    float fbm = n1 * 0.65f + n2 * 0.35f;

                    float radius = r + (fbm - 0.5f) * 0.32f;
                    float alpha = 1f - Mathf.SmoothStep(0.28f, 0.72f, radius);
                    float edgeCut = 1f - Mathf.SmoothStep(0.75f, 0.85f, r);
                    alpha = Mathf.Clamp01(alpha * edgeCut * 0.92f);
                    if (alpha <= 0.003f) alpha = 0f;

                    pixels[y * k_TexSize + x] = new Color(0.05f, 0.03f, 0.06f, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return tex;
        }

        private static Texture2D GenerateScorchEmberTexture()
        {
            Texture2D tex = CreateBlankTex("VFX_ScorchEmber");
            Color[] pixels = new Color[k_TexSize * k_TexSize];

            for (int y = 0; y < k_TexSize; y++)
            {
                float vy = (y / (float)(k_TexSize - 1)) * 2f - 1f;
                for (int x = 0; x < k_TexSize; x++)
                {
                    float vx = (x / (float)(k_TexSize - 1)) * 2f - 1f;
                    float r = Mathf.Sqrt(vx * vx + vy * vy);
                    float n1 = ValueNoise(vx * 4.5f + 2.7f, vy * 4.5f + 9.4f);
                    float core = Mathf.Exp(-(r * r) / (2f * 0.16f * 0.16f));
                    float ring = Mathf.Exp(-((r - 0.30f) * (r - 0.30f)) / (2f * 0.085f * 0.085f)) * (0.45f + 0.55f * n1);
                    float edgeCut = 1f - Mathf.SmoothStep(0.50f, 0.65f, r);
                    float alpha = Mathf.Clamp01((core + ring) * edgeCut);
                    if (alpha <= 0.002f) alpha = 0f;
                    float rgb = alpha > 0.002f ? 1f : 0f;
                    pixels[y * k_TexSize + x] = new Color(rgb, rgb, rgb, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return tex;
        }

        private static Texture2D GenerateOverdriveConeTexture()
        {
            Texture2D tex = new Texture2D(k_TexSize, k_TexSize, TextureFormat.RGBA32, mipChain: false);
            tex.name = "VFX_OverdriveCone";
            tex.wrapModeU = TextureWrapMode.Repeat;
            tex.wrapModeV = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            Color[] pixels = new Color[k_TexSize * k_TexSize];

            for (int y = 0; y < k_TexSize; y++)
            {
                float v = y / (float)(k_TexSize - 1);
                float baseGlow = Mathf.SmoothStep(0.0f, 0.08f, v);
                float lengthFade = Mathf.Pow(1f - v, 1.55f);
                float env = baseGlow * lengthFade;

                for (int x = 0; x < k_TexSize; x++)
                {
                    float u = x / (float)(k_TexSize - 1);
                    float angle = u * Mathf.PI * 2f;
                    float s1 = ValueNoise(Mathf.Cos(angle) * 2.5f + 4.0f, v * 5.0f + 1.3f);
                    float s2 = ValueNoise(Mathf.Sin(angle) * 4.0f + 9.0f, v * 9.0f + 5.7f);
                    float streaks = 0.55f + 0.45f * (s1 * 0.65f + s2 * 0.35f);
                    float machRings = 0.80f + 0.20f * Mathf.Sin(v * 26f);
                    float alpha = Mathf.Clamp01(env * streaks * machRings * 1.15f);
                    if (alpha <= 0.002f) alpha = 0f;
                    float rgb = alpha > 0.002f ? 1f : 0f;
                    pixels[y * k_TexSize + x] = new Color(rgb, rgb, rgb, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return tex;
        }

        private static Texture2D GenerateRadialSpeedlinesTexture()
        {
            const int k_Size = 512;
            Texture2D tex = new Texture2D(k_Size, k_Size, TextureFormat.RGBA32, mipChain: false);
            tex.name = "VFX_RadialSpeedlines";
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            Color[] pixels = new Color[k_Size * k_Size];

            for (int y = 0; y < k_Size; y++)
            {
                float vy = (y / (float)(k_Size - 1)) * 2f - 1f;
                for (int x = 0; x < k_Size; x++)
                {
                    float vx = (x / (float)(k_Size - 1)) * 2f - 1f;
                    float r = Mathf.Sqrt(vx * vx + vy * vy);
                    if (r < 0.42f || r > 0.98f)
                    {
                        pixels[y * k_Size + x] = new Color(0f, 0f, 0f, 0f);
                        continue;
                    }

                    float ang = Mathf.Atan2(vy, vx) + Mathf.PI;
                    float u = ang / (Mathf.PI * 2f);
                    float radialIn = Mathf.InverseLerp(0.42f, 0.76f, r);
                    float radialOutFade = 1f - Mathf.SmoothStep(0.84f, 0.98f, r);

                    float n1 = ValueNoise(u * 64f + 3.1f, r * 0.9f + 0.7f);
                    float n2 = ValueNoise(u * 128f + 17.3f, r * 1.4f + 4.2f);
                    float streakRaw = n1 * 0.60f + n2 * 0.40f;
                    float streak = Mathf.SmoothStep(0.72f, 0.92f, streakRaw);

                    float alpha = Mathf.Clamp01(streak * Mathf.Pow(radialIn, 1.3f) * radialOutFade * 0.85f);
                    if (alpha <= 0.002f) alpha = 0f;
                    float colorMix = 0.5f + 0.5f * Mathf.Sin(ang * 3f + n1 * 2.0f);
                    pixels[y * k_Size + x] = Color.Lerp(new Color(0.18f, 0.95f, 1.0f, alpha), new Color(1.0f, 0.24f, 0.78f, alpha), colorMix);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return tex;
        }

        private static Texture2D GenerateGlowingDotTexture()
        {
            Texture2D tex = CreateBlankTex("VFX_GlowingDot");
            Color[] pixels = new Color[k_TexSize * k_TexSize];

            for (int y = 0; y < k_TexSize; y++)
            {
                float vy = (y / (float)(k_TexSize - 1)) * 2f - 1f;
                for (int x = 0; x < k_TexSize; x++)
                {
                    float vx = (x / (float)(k_TexSize - 1)) * 2f - 1f;
                    float r = Mathf.Sqrt(vx * vx + vy * vy);

                    float solidCore = 1f - Mathf.SmoothStep(0.32f, 0.44f, r);
                    float softHalo = Mathf.Exp(-(r * r) / (2f * 0.24f * 0.24f)) * 0.62f;
                    float edgeCut = 1f - Mathf.SmoothStep(0.76f, 0.88f, r);
                    float alpha = Mathf.Clamp01((solidCore + softHalo) * edgeCut);
                    if (alpha <= 0.002f) alpha = 0f;
                    float rgb = alpha > 0.002f ? 1f : 0f;
                    pixels[y * k_TexSize + x] = new Color(rgb, rgb, rgb, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return tex;
        }

        private static Texture2D GenerateShockwaveBandTexture()
        {
            Texture2D tex = new Texture2D(k_TexSize, k_TexSize, TextureFormat.RGBA32, mipChain: false);
            tex.name = "VFX_ShockwaveBand";
            tex.wrapModeU = TextureWrapMode.Repeat;
            tex.wrapModeV = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            Color[] pixels = new Color[k_TexSize * k_TexSize];

            for (int y = 0; y < k_TexSize; y++)
            {
                float v = y / (float)(k_TexSize - 1);
                float leadingRidge = Mathf.Exp(-Mathf.Pow((v - 0.80f) / 0.045f, 2f));
                float secondaryRipple = Mathf.Exp(-Mathf.Pow((v - 0.56f) / 0.075f, 2f)) * 0.42f;
                float innerTail = (v < 0.80f) ? Mathf.Exp(-Mathf.Pow((0.80f - v) / 0.22f, 2f)) * 0.48f : 0f;
                float innerFade = Mathf.SmoothStep(0.02f, 0.18f, v);
                float outerFade = 1f - Mathf.SmoothStep(0.84f, 0.97f, v);
                float radialProfile = (leadingRidge + secondaryRipple + innerTail) * innerFade * outerFade;

                for (int x = 0; x < k_TexSize; x++)
                {
                    float u = x / (float)(k_TexSize - 1);
                    float angle = u * Mathf.PI * 2f;
                    float cx = Mathf.Cos(angle);
                    float sy = Mathf.Sin(angle);
                    float streak1 = ValueNoise(cx * 5.0f + 7.2f, sy * 5.0f + v * 2.5f + 3.1f);
                    float streak2 = ValueNoise(cx * 12.0f + 19.4f, sy * 12.0f + v * 4.0f + 11.7f);
                    float radialEnergy = 0.68f + 0.32f * (streak1 * 0.65f + streak2 * 0.35f);

                    float alpha = Mathf.Clamp01(radialProfile * radialEnergy * 1.15f);
                    if (alpha <= 0.002f) alpha = 0f;
                    float rgb = alpha > 0.002f ? 1f : 0f;
                    pixels[y * k_TexSize + x] = new Color(rgb, rgb, rgb, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return tex;
        }

        private static Texture2D GenerateWhiteSolidTexture()
        {
            Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, mipChain: false);
            tex.name = "VFX_WhiteSolid";
            Color[] pixels = new Color[16];
            for (int i = 0; i < 16; i++) pixels[i] = Color.white;
            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return tex;
        }
    }
}
