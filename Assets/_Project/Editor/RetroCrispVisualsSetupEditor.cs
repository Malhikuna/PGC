using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace SpaceDorr.Editor
{
    /// <summary>
    /// Tool Editor 1-klik untuk memasang/menonaktifkan gaya visual Stylized Retro-Crisp (URP Full Screen Pass):
    /// Depth + Normal tinted outline + Soft Luminance Posterization + Subtle Bayer Dither.
    /// Injeksi di BeforeRenderingTransparents agar World-Space UI &amp; VFX laser tetap tajam.
    /// </summary>
    public static class RetroCrispVisualsSetupEditor
    {
        private const string k_ShaderPath = "Assets/_Project/Art/Shaders/SpaceDorr_RetroCrispPost.shader";
        private const string k_MatPath = "Assets/_Project/Art/Shaders/Mat_RetroCrispPost.mat";
        private const string k_FeatureName = "RetroCrispPostProcess";

        private static readonly string[] s_rendererPaths =
        {
            "Assets/_Project/Settings/PC_Renderer.asset",
            "Assets/_Project/Settings/Mobile_Renderer.asset"
        };

        [MenuItem("Tools/Space Dorr/Visuals/Enable Retro-Crisp Style (URP)", false, 250)]
        public static void EnableRetroCrispStyle()
        {
            ApplyToRenderers(enable: true);
        }

        [MenuItem("Tools/Space Dorr/Visuals/Disable Retro-Crisp Style (URP)", false, 251)]
        public static void DisableRetroCrispStyle()
        {
            ApplyToRenderers(enable: false);
        }

        private static void ApplyToRenderers(bool enable)
        {
            Material mat = EnsureMaterial();
            if (mat == null)
            {
                Debug.LogError($"[RetroCrispVisuals] Shader tidak ditemukan di {k_ShaderPath}. Tunggu Unity selesai import shader.");
                return;
            }

            int updated = 0;
            for (int i = 0; i < s_rendererPaths.Length; i++)
            {
                UniversalRendererData rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(s_rendererPaths[i]);
                if (rendererData == null) continue;

                FullScreenPassRendererFeature feature = FindOrCreateFeature(rendererData);
                if (feature == null) continue;

                feature.injectionPoint = FullScreenPassRendererFeature.InjectionPoint.BeforeRenderingTransparents;
                feature.fetchColorBuffer = true;
                feature.requirements = ScriptableRenderPassInput.Color | ScriptableRenderPassInput.Depth | ScriptableRenderPassInput.Normal;
                feature.passMaterial = mat;
                feature.passIndex = 0;
                feature.bindDepthStencilAttachment = false;
                feature.SetActive(enable);

                EditorUtility.SetDirty(feature);
                EditorUtility.SetDirty(rendererData);
                rendererData.SetDirty();
                updated++;
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[RetroCrispVisuals] Stylized Retro-Crisp {(enable ? "AKTIF" : "NONAKTIF")} pada {updated} URP Renderer.");
        }

        private static Material EnsureMaterial()
        {
            Shader shader = AssetDatabase.LoadAssetAtPath<Shader>(k_ShaderPath);
            if (shader == null)
            {
                shader = Shader.Find("SpaceDorr/PostProcess/RetroCrispPost");
            }
            if (shader == null) return null;

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(k_MatPath);
            if (mat == null)
            {
                mat = new Material(shader);
                mat.name = "Mat_RetroCrispPost";
                AssetDatabase.CreateAsset(mat, k_MatPath);
            }
            else if (mat.shader != shader)
            {
                mat.shader = shader;
            }

            mat.SetFloat("_OutlineStrength", 0.50f);
            mat.SetFloat("_OutlineThickness", 1.0f);
            mat.SetColor("_OutlineTint", new Color(0.14f, 0.16f, 0.24f, 1f));
            mat.SetFloat("_DepthThreshold", 0.35f);
            mat.SetFloat("_NormalThreshold", 0.42f);
            mat.SetFloat("_OutlineFadeStart", 35f);
            mat.SetFloat("_OutlineFadeEnd", 95f);
            mat.SetFloat("_PosterizeSteps", 11f);
            mat.SetFloat("_PosterizeSoftness", 0.35f);
            mat.SetFloat("_PosterizeStrength", 0.35f);
            mat.SetFloat("_DitherStrength", 0.018f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static FullScreenPassRendererFeature FindOrCreateFeature(UniversalRendererData rendererData)
        {
            for (int i = 0; i < rendererData.rendererFeatures.Count; i++)
            {
                ScriptableRendererFeature existing = rendererData.rendererFeatures[i];
                if (existing is FullScreenPassRendererFeature fsp && existing.name == k_FeatureName)
                {
                    return fsp;
                }
            }

            FullScreenPassRendererFeature created = ScriptableObject.CreateInstance<FullScreenPassRendererFeature>();
            created.name = k_FeatureName;
            AssetDatabase.AddObjectToAsset(created, rendererData);

            SerializedObject so = new SerializedObject(rendererData);
            SerializedProperty listProp = so.FindProperty("m_RendererFeatures");
            SerializedProperty mapProp = so.FindProperty("m_RendererFeatureMap");
            if (listProp != null)
            {
                int idx = listProp.arraySize;
                listProp.InsertArrayElementAtIndex(idx);
                listProp.GetArrayElementAtIndex(idx).objectReferenceValue = created;

                if (mapProp != null && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(created, out string _, out long localId))
                {
                    mapProp.InsertArrayElementAtIndex(idx);
                    mapProp.GetArrayElementAtIndex(idx).longValue = localId;
                }

                so.ApplyModifiedPropertiesWithoutUndo();
            }

            return created;
        }
    }
}
