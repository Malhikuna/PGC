using SpaceDorr.Core;
using SpaceDorr.Spaceship;
using Unity.Behavior;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SpaceDorr.Editor
{
    /// <summary>
    /// Tool Editor untuk memasang Behavior Graph (EnemySpaceship_BT & AllySpaceship_BT)
    /// ke GameManager dan pesawat sekutu di scene aktif.
    /// </summary>
    public static class BehaviorGraphToolsEditor
    {
        [MenuItem("Tools/Space Dorr/AI/Attach Enemy Behavior Graph to GameManager")]
        public static void AttachEnemyBehaviorGraphToGameManager()
        {
            string[] guids = AssetDatabase.FindAssets("t:BehaviorGraph");
            if (guids == null || guids.Length == 0)
            {
                Debug.LogWarning("[SpaceDorr AI] Belum ada asset BehaviorGraph di project. Buat dulu EnemySpaceship_BT.asset via Create -> Behavior -> Behavior Graph.");
                return;
            }

            BehaviorGraph selectedGraph = null;
            string selectedPath = null;
            BehaviorGraph firstGraph = null;
            string firstPath = null;

            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                BehaviorGraph g = AssetDatabase.LoadAssetAtPath<BehaviorGraph>(path);
                if (g == null) continue;

                if (firstGraph == null)
                {
                    firstGraph = g;
                    firstPath = path;
                }

                if (g.name.IndexOf("EnemySpaceship_BT", System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    selectedGraph = g;
                    selectedPath = path;
                    break;
                }
            }

            if (selectedGraph == null && guids.Length == 1)
            {
                selectedGraph = firstGraph;
                selectedPath = firstPath;
            }

            if (selectedGraph == null)
            {
                Debug.LogWarning("[SpaceDorr AI] Ditemukan beberapa BehaviorGraph, namun tidak ada yang bernama 'EnemySpaceship_BT'. Assign manual ke GameManager.enemyBehaviorGraph atau beri nama 'EnemySpaceship_BT'.");
                return;
            }

            GameManager gm = Object.FindAnyObjectByType<GameManager>();
            if (gm == null)
            {
                Debug.LogWarning("[SpaceDorr AI] GameManager tidak ditemukan di scene aktif.");
                return;
            }

            gm.enemyBehaviorGraph = selectedGraph;
            EditorUtility.SetDirty(gm);
            EditorSceneManager.MarkSceneDirty(gm.gameObject.scene);
            Debug.Log($"[SpaceDorr AI] Berhasil memasang Behavior Graph '{selectedGraph.name}' ({selectedPath}) ke GameManager.enemyBehaviorGraph.");
        }

        [MenuItem("Tools/Space Dorr/AI/Attach Ally Behavior Graph to Scene Allies")]
        public static void AttachAllyBehaviorGraphToSceneAllies()
        {
            string[] guids = AssetDatabase.FindAssets("t:BehaviorGraph");
            if (guids == null || guids.Length == 0)
            {
                Debug.LogWarning("[SpaceDorr AI] Belum ada asset BehaviorGraph di project. Buat dulu AllySpaceship_BT.asset via Create -> Behavior -> Behavior Graph.");
                return;
            }

            BehaviorGraph selectedGraph = null;
            string selectedPath = null;

            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                BehaviorGraph g = AssetDatabase.LoadAssetAtPath<BehaviorGraph>(path);
                if (g == null) continue;

                if (g.name.IndexOf("AllySpaceship_BT", System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    selectedGraph = g;
                    selectedPath = path;
                    break;
                }
            }

            if (selectedGraph == null)
            {
                Debug.LogWarning("[SpaceDorr AI] Graph bernama 'AllySpaceship_BT' tidak ditemukan. Pastikan nama asset mengandung 'AllySpaceship_BT'.");
                return;
            }

            SpaceshipNPC[] allies = Object.FindObjectsByType<SpaceshipNPC>();
            if (allies == null || allies.Length == 0)
            {
                Debug.LogWarning("[SpaceDorr AI] Tidak ada SpaceshipNPC (Ally) di scene aktif.");
                return;
            }

            Scene activeScene = SceneManager.GetActiveScene();
            int updatedCount = 0;
            for (int i = 0; i < allies.Length; i++)
            {
                SpaceshipNPC ally = allies[i];
                if (ally == null) continue;

                BehaviorGraphAgent agent = ally.GetComponent<BehaviorGraphAgent>();
                if (agent == null)
                {
                    agent = ally.gameObject.AddComponent<BehaviorGraphAgent>();
                }

                agent.Graph = selectedGraph;
                ally.useExternalBehaviorTree = true;
                EditorUtility.SetDirty(agent);
                EditorUtility.SetDirty(ally);
                updatedCount++;
            }

            if (updatedCount > 0)
            {
                EditorSceneManager.MarkSceneDirty(activeScene);
                Debug.Log($"[SpaceDorr AI] Berhasil memasang Behavior Graph '{selectedGraph.name}' ({selectedPath}) ke {updatedCount} pesawat Ally (SpaceshipNPC).");
            }
        }
    }
}
