using UnityEngine;

namespace SpaceDorr.Building
{
    /// <summary>
    /// Konfigurasi visual kosmetik untuk variasi deposit mineral di setiap Expansion Zone (GDD §3.5).
    /// Semua jenis mineral menghasilkan resource Raw Minerals yang sama pada MVP.
    /// </summary>
    [CreateAssetMenu(fileName = "Mineral_New", menuName = "Space Dorr/Data/Mineral Visual (Cosmetic)")]
    public class MineralVisualSO : ScriptableObject
    {
        [SerializeField] private string m_mineralId = "mineral_id";
        [SerializeField] private string m_displayName = "Mineral";
        [SerializeField] private Color m_accentColor = Color.cyan;
        [SerializeField] private Material m_rockMaterial;
        [SerializeField] private GameObject m_nodeMeshPrefab;

        public string MineralId => m_mineralId;
        public string DisplayName => m_displayName;
        public Color AccentColor => m_accentColor;
        public Material RockMaterial => m_rockMaterial;
        public GameObject NodeMeshPrefab => m_nodeMeshPrefab;

#if UNITY_EDITOR
        /// <summary>Helper konfigurasi khusus tool Editor generator.</summary>
        public void EditorConfigure(string mineralId, string displayName, Color accentColor)
        {
            m_mineralId = mineralId;
            m_displayName = displayName;
            m_accentColor = accentColor;
        }
#endif
    }
}
