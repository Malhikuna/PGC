using System.Collections.Generic;
using UnityEngine;

namespace SpaceDorr.Combat
{
    /// <summary>
    /// Generator dan cache prosedural untuk seluruh mesh, tekstur sprite 256x256, dan material URP
    /// yang dipakai bersama oleh sistem ledakan, laser alien, dan overdrive NOS (tanpa aset eksternal).
    /// </summary>
    public static partial class SpaceshipVFXTextures
    {
        private const int k_TexSize = 256;

        private static Mesh s_cachedSphereMesh;
        private static Mesh s_cachedIcosphereMesh;
        private static Mesh s_cachedShockwaveRingMesh;
        private static Mesh s_cachedImpactSpikesMesh;
        private static Mesh s_cachedDebrisShardMesh;

        private static Texture2D s_softCloudTex;
        private static Texture2D s_glowingDotTex;
        private static Texture2D s_hollowRingTex;
        private static Texture2D s_starFlareTex;
        private static Texture2D s_streakTex;
        private static Texture2D s_laserBeamTex;
        private static Texture2D s_scorchCharTex;
        private static Texture2D s_scorchEmberTex;
        private static Texture2D s_overdriveConeTex;
        private static Texture2D s_radialSpeedlinesTex;
        private static Texture2D s_shockwaveBandTex;
        private static Texture2D s_whiteSolidTex;

        private static Material s_toonDissolveFireMat;
        private static Material s_alphaCloudMat;
        private static Material s_alphaScorchMat;
        private static Material s_additiveCloudMat;
        private static Material s_additiveDotMat;
        private static Material s_additiveRingMat;
        private static Material s_additiveFlareMat;
        private static Material s_additiveStreakMat;
        private static Material s_additiveLaserBeamMat;
        private static Material s_additiveScorchEmberMat;
        private static Material s_additiveOverdriveConeMat;
        private static Material s_additiveShockwaveBandMat;
        private static Material s_additiveImpactSpikesMat;

        public static Mesh CachedSphereMesh
        {
            get
            {
                if (s_cachedSphereMesh == null)
                {
                    GameObject temp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    MeshFilter mf = temp.GetComponent<MeshFilter>();
                    if (mf != null) s_cachedSphereMesh = mf.sharedMesh;
                    if (Application.isPlaying) Object.Destroy(temp);
                    else Object.DestroyImmediate(temp);
                }
                return s_cachedSphereMesh;
            }
        }

        public static Mesh CachedIcosphereMesh => s_cachedIcosphereMesh ??= BuildIcosphereMesh(subdivisions: 3, radius: 0.5f);
        public static Mesh CachedShockwaveRingMesh => s_cachedShockwaveRingMesh ??= BuildShockwaveRingMesh(segments: 56, innerRadius: 0.34f, outerRadius: 1.0f);
        public static Mesh CachedImpactSpikesMesh => s_cachedImpactSpikesMesh ??= BuildImpactSpikesMesh();
        public static Mesh CachedDebrisShardMesh => s_cachedDebrisShardMesh ??= BuildDebrisShardMesh();

        public static Texture2D SoftCloudTex => s_softCloudTex ??= GenerateSoftCloudTexture();
        public static Texture2D GlowingDotTex => s_glowingDotTex ??= GenerateGlowingDotTexture();
        public static Texture2D HollowRingTex => s_hollowRingTex ??= GenerateHollowRingTexture();
        public static Texture2D StarFlareTex => s_starFlareTex ??= GenerateStarFlareTexture();
        public static Texture2D StreakTex => s_streakTex ??= GenerateStreakTexture();
        public static Texture2D LaserBeamTex => s_laserBeamTex ??= GenerateLaserBeamTexture();
        public static Texture2D ScorchCharTex => s_scorchCharTex ??= GenerateScorchCharTexture();
        public static Texture2D ScorchEmberTex => s_scorchEmberTex ??= GenerateScorchEmberTexture();
        public static Texture2D OverdriveConeTex => s_overdriveConeTex ??= GenerateOverdriveConeTexture();
        public static Texture2D RadialSpeedlinesTex => s_radialSpeedlinesTex ??= GenerateRadialSpeedlinesTexture();
        public static Texture2D ShockwaveBandTex => s_shockwaveBandTex ??= GenerateShockwaveBandTexture();
        public static Texture2D WhiteSolidTex => s_whiteSolidTex ??= GenerateWhiteSolidTexture();

        public static Material ToonDissolveFireMat
        {
            get
            {
                if (s_toonDissolveFireMat == null)
                {
                    Shader toonShader = Shader.Find("SpaceDorr/ToonExplosionParticle");
                    if (toonShader != null)
                    {
                        s_toonDissolveFireMat = new Material(toonShader);
                        s_toonDissolveFireMat.SetColor("_DeepShadowColor", new Color(0.22f, 0.025f, 0.46f, 1.0f));
                        s_toonDissolveFireMat.SetColor("_ShadowColor", new Color(0.40f, 0.05f, 0.74f, 1.0f));
                        s_toonDissolveFireMat.SetColor("_MidColor", new Color(1.46f, 0.16f, 1.56f, 1.0f));
                        s_toonDissolveFireMat.SetColor("_CoreColor", new Color(2.40f, 1.96f, 2.55f, 1.0f));
                        s_toonDissolveFireMat.SetColor("_RimColor", new Color(1.36f, 0.36f, 1.56f, 1.0f));
                        s_toonDissolveFireMat.SetFloat("_EdgeWidth", 0.115f);
                    }
                    else
                    {
                        return AlphaCloudMat;
                    }
                }
                return s_toonDissolveFireMat;
            }
        }

        public static Material AdditiveShockwaveBandMat => s_additiveShockwaveBandMat ??= CreateCustomParticleMaterial("SpaceDorr/AdditiveParticle", ShockwaveBandTex, 2.6f, 0.0f, 3008, additive: true);
        public static Material AdditiveImpactSpikesMat => s_additiveImpactSpikesMat ??= CreateCustomParticleMaterial("SpaceDorr/AdditiveParticle", WhiteSolidTex, 2.8f, 0.0f, 3010, additive: true);
        public static Material AdditiveDotMat => s_additiveDotMat ??= CreateParticleMaterial(GlowingDotTex, additive: true);
        public static Material AlphaCloudMat => s_alphaCloudMat ??= CreateParticleMaterial(SoftCloudTex, additive: false);
        public static Material AdditiveCloudMat => s_additiveCloudMat ??= CreateParticleMaterial(SoftCloudTex, additive: true);
        public static Material AdditiveRingMat => s_additiveRingMat ??= CreateParticleMaterial(HollowRingTex, additive: true);
        public static Material AdditiveFlareMat => s_additiveFlareMat ??= CreateParticleMaterial(StarFlareTex, additive: true);
        public static Material AdditiveStreakMat => s_additiveStreakMat ??= CreateParticleMaterial(StreakTex, additive: true);
        public static Material AdditiveLaserBeamMat => s_additiveLaserBeamMat ??= CreateCustomParticleMaterial("SpaceDorr/AdditiveParticle", LaserBeamTex, 2.4f, 0.0f, 3000, additive: true);
        public static Material AlphaScorchMat => s_alphaScorchMat ??= CreateCustomParticleMaterial("SpaceDorr/AlphaParticle", ScorchCharTex, 1.0f, 0.0f, 2995, additive: false);
        public static Material AdditiveScorchEmberMat => s_additiveScorchEmberMat ??= CreateCustomParticleMaterial("SpaceDorr/AdditiveParticle", ScorchEmberTex, 2.2f, 0.0f, 2996, additive: true);
        public static Material AdditiveOverdriveConeMat => s_additiveOverdriveConeMat ??= CreateCustomParticleMaterial("SpaceDorr/AdditiveParticle", OverdriveConeTex, 2.2f, 0.0f, 3005, additive: true);

        private static Material CreateCustomParticleMaterial(string shaderName, Texture2D tex, float intensity, float edgeFade, int renderQueue, bool additive)
        {
            Shader customShader = Shader.Find(shaderName);
            if (customShader != null)
            {
                Material mat = new Material(customShader);
                mat.SetTexture("_MainTex", tex);
                if (mat.HasProperty("_Intensity")) mat.SetFloat("_Intensity", intensity);
                if (mat.HasProperty("_EdgeFade")) mat.SetFloat("_EdgeFade", edgeFade);
                mat.renderQueue = renderQueue;
                return mat;
            }
            return CreateParticleMaterial(tex, additive);
        }

        private static Material CreateParticleMaterial(Texture2D tex, bool additive)
        {
            Shader customShader = Shader.Find(additive ? "SpaceDorr/AdditiveParticle" : "SpaceDorr/AlphaParticle");
            if (customShader != null)
            {
                Material customMat = new Material(customShader);
                customMat.SetTexture("_MainTex", tex);
                if (customMat.HasProperty("_Intensity")) customMat.SetFloat("_Intensity", additive ? 1.35f : 1.0f);
                if (customMat.HasProperty("_EdgeFade")) customMat.SetFloat("_EdgeFade", 1.0f);
                customMat.renderQueue = 3000;
                return customMat;
            }

            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null) shader = Shader.Find("Particles/Standard Unlit");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Unlit");

            Material mat = new Material(shader);
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);

            mat.SetOverrideTag("RenderType", "Transparent");
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", additive ? 2f : 0f);
            if (mat.HasProperty("_SrcBlend")) mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetInt("_DstBlend", (int)(additive ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
            if (mat.HasProperty("_SrcBlendAlpha")) mat.SetInt("_SrcBlendAlpha", (int)(additive ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.SrcAlpha));
            if (mat.HasProperty("_DstBlendAlpha")) mat.SetInt("_DstBlendAlpha", (int)(additive ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
            if (mat.HasProperty("_ZWrite")) mat.SetInt("_ZWrite", 0);
            if (mat.HasProperty("_Cull")) mat.SetInt("_Cull", (int)UnityEngine.Rendering.CullMode.Off);

            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            if (additive)
            {
                mat.EnableKeyword("_BLENDMODE_ADD");
                mat.DisableKeyword("_BLENDMODE_ALPHA");
            }
            else
            {
                mat.EnableKeyword("_BLENDMODE_ALPHA");
                mat.DisableKeyword("_BLENDMODE_ADD");
            }
            mat.renderQueue = 3000;
            return mat;
        }
    }
}
