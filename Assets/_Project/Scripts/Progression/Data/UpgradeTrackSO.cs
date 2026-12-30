using UnityEngine;

namespace SpaceDorr.Progression
{
    public enum UpgradeScope
    {
        Global,
        Individual,
        Conversion
    }

    /// <summary>
    /// Definisi jalur peningkatan bertingkat (Global Tech, Individual Facility, Storage/Generator Capacity,
    /// serta durasi tetap konversi Standard ke Large).
    /// </summary>
    [CreateAssetMenu(fileName = "Upgrade_New", menuName = "Space Dorr/Data/Upgrade Track")]
    public class UpgradeTrackSO : ScriptableObject
    {
        [SerializeField] private string m_trackId = "upgrade_id";
        [SerializeField] private string m_displayName = "Upgrade Track";
        [SerializeField] private UpgradeScope m_scope = UpgradeScope.Global;
        [SerializeField] private int[] m_costPerLevel;
        [SerializeField] private float[] m_bonusValuePerLevel;
        [Tooltip("Durasi tetap konversi Standard -> Large dalam detik (GDD v6.2: 120 detik).")]
        [SerializeField] private float m_conversionDurationSeconds = 120f;

        public string TrackId => m_trackId;
        public string DisplayName => m_displayName;
        public UpgradeScope Scope => m_scope;
        public int MaxLevel => m_costPerLevel != null ? m_costPerLevel.Length : 0;
        public float ConversionDurationSeconds => m_conversionDurationSeconds;

        /// <summary>Mengembalikan biaya Credits untuk naik dari currentLevel ke currentLevel + 1, atau -1 jika sudah maksimal.</summary>
        public int GetCostForNextLevel(int currentLevel)
        {
            if (m_costPerLevel == null || currentLevel < 0 || currentLevel >= m_costPerLevel.Length)
            {
                return -1;
            }
            return m_costPerLevel[currentLevel];
        }

        /// <summary>Mengembalikan nilai bonus kumulatif pada level tertentu (level 0 = 0).</summary>
        public float GetBonusAtLevel(int level)
        {
            if (level <= 0 || m_bonusValuePerLevel == null || m_bonusValuePerLevel.Length == 0)
            {
                return 0f;
            }
            int index = Mathf.Clamp(level - 1, 0, m_bonusValuePerLevel.Length - 1);
            return m_bonusValuePerLevel[index];
        }

#if UNITY_EDITOR
        /// <summary>Helper konfigurasi khusus tool Editor generator.</summary>
        public void EditorConfigure(
            string trackId,
            string displayName,
            UpgradeScope scope,
            int[] costPerLevel,
            float[] bonusValuePerLevel,
            float conversionDurationSeconds = 120f)
        {
            m_trackId = trackId;
            m_displayName = displayName;
            m_scope = scope;
            m_costPerLevel = costPerLevel;
            m_bonusValuePerLevel = bonusValuePerLevel;
            m_conversionDurationSeconds = conversionDurationSeconds;
        }
#endif
    }
}
