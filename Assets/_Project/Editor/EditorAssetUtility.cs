using UnityEditor;
using UnityEngine;

namespace SpaceDorr.Editor
{
    /// <summary>
    /// Utilitas bersama untuk script Editor Space Dorr (membuat folder & material URP Lit).
    /// </summary>
    public static class EditorAssetUtility
    {
        /// <summary>Memastikan seluruh hirarki folder di dalam Assets/ tersedia.</summary>
        public static void EnsureFolderExists(string folderPath)
        {
            if (AssetDatabase.IsValidFolder(folderPath)) return;
            string parent = System.IO.Path.GetDirectoryName(folderPath).Replace("\\", "/");
            string leaf = System.IO.Path.GetFileName(folderPath);
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolderExists(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }

        /// <summary>Membuat atau memperbarui material URP Lit beserta parameter emisi HDR opsional.</summary>
        public static Material CreateOrUpdateUrpLitMaterial(
            Shader urpLit,
            string folderPath,
            string matName,
            Color baseColor,
            float metallic,
            float smoothness,
            Color emissionColor,
            float emissionIntensity)
        {
            EnsureFolderExists(folderPath);
            string path = $"{folderPath}/{matName}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(urpLit);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = urpLit;
            }

            mat.SetColor("_BaseColor", baseColor);
            mat.SetColor("_Color", baseColor);
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);

            if (emissionIntensity > 0.01f)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emissionColor * emissionIntensity);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            else
            {
                mat.DisableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", Color.black);
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
