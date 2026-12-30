using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SpaceDorr.Editor
{
    /// <summary>
    /// Tool Editor untuk mengelompokkan root GameObject di scene GamePlay ke folder section rapi.
    /// </summary>
    public static class SceneHierarchyToolsEditor
    {
        [MenuItem("Tools/Space Dorr/Scene/Organize GamePlay Hierarchy")]
        public static void OrganizeGamePlayHierarchy()
        {
            Scene activeScene = SceneManager.GetActiveScene();
            if (!activeScene.isLoaded)
            {
                Debug.LogWarning("[SpaceDorr] Tidak ada scene aktif yang termuat.");
                return;
            }

            GameObject managersRoot = GetOrCreateHierarchySection(activeScene, "--- MANAGERS ---", 0);
            GameObject camerasRoot = GetOrCreateHierarchySection(activeScene, "--- CAMERAS & LIGHTING ---", 1);
            GameObject unitsRoot = GetOrCreateHierarchySection(activeScene, "--- PLAYER & SHIPS ---", 2);
            GameObject stationRoot = GetOrCreateHierarchySection(activeScene, "--- STATION ---", 3);
            GameObject worldRoot = GetOrCreateHierarchySection(activeScene, "--- WORLD & PLANETS ---", 4);
            GameObject uiRoot = GetOrCreateHierarchySection(activeScene, "--- UI ---", 5);

            GameObject[] roots = activeScene.GetRootGameObjects();
            int movedCount = 0;

            for (int i = 0; i < roots.Length; i++)
            {
                GameObject go = roots[i];
                if (go == null || go.name.StartsWith("---")) continue;

                Transform targetParent = ClassifyHierarchyParent(go.name, managersRoot, camerasRoot, unitsRoot, stationRoot, worldRoot, uiRoot);
                if (targetParent != null)
                {
                    Undo.SetTransformParent(go.transform, targetParent, true, "Organize GamePlay Hierarchy");
                    movedCount++;
                }
            }

            // Ensure clean top-to-bottom section order in Hierarchy
            managersRoot.transform.SetSiblingIndex(0);
            camerasRoot.transform.SetSiblingIndex(1);
            unitsRoot.transform.SetSiblingIndex(2);
            stationRoot.transform.SetSiblingIndex(3);
            worldRoot.transform.SetSiblingIndex(4);
            uiRoot.transform.SetSiblingIndex(5);

            EditorSceneManager.MarkSceneDirty(activeScene);
            Debug.Log($"[SpaceDorr] Hierarchy scene '{activeScene.name}' berhasil dirapikan ({movedCount} objek dikelompokkan). Tekan Ctrl+S untuk menyimpan scene.");
        }

        private static GameObject GetOrCreateHierarchySection(Scene scene, string sectionName, int siblingIndex)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i] != null && roots[i].name == sectionName)
                {
                    return roots[i];
                }
            }

            GameObject section = new GameObject(sectionName);
            Undo.RegisterCreatedObjectUndo(section, "Create Hierarchy Section");
            section.transform.position = Vector3.zero;
            section.transform.rotation = Quaternion.identity;
            section.transform.localScale = Vector3.one;
            section.transform.SetSiblingIndex(siblingIndex);
            return section;
        }

        private static Transform ClassifyHierarchyParent(
            string objName,
            GameObject managersRoot,
            GameObject camerasRoot,
            GameObject unitsRoot,
            GameObject stationRoot,
            GameObject worldRoot,
            GameObject uiRoot)
        {
            if (objName == "GameManager" || objName == "AudioManager")
                return managersRoot.transform;

            if (objName == "Main Camera" || objName == "Camera" || objName == "Cameras" ||
                objName == "Global Volume" || objName == "Reflection Probe" ||
                objName.StartsWith("StationAlertLighting"))
                return camerasRoot.transform;

            if (objName == "Jammo_Player" || objName.StartsWith("StarSparrow") || objName.StartsWith("Spaceship"))
                return unitsRoot.transform;

            if (objName == "_Level" || objName.StartsWith("_Static_Animated") ||
                objName.StartsWith("_The_Doors") || objName == "_Props" || objName == "_Cache_Misere")
                return stationRoot.transform;

            if (objName == "fbx" || objName == "Env" || objName == "orange_planet" ||
                objName == "forest" || objName == "ice_gray" || objName == "egipt" ||
                objName == "pine" || objName == "ice" || objName.StartsWith("SpaceEnvironment"))
                return worldRoot.transform;

            if (objName == "Gameplay_HealthHUD_Canvas" || objName == "EventSystem")
                return uiRoot.transform;

            return null;
        }
    }
}
