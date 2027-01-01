using UnityEngine;

namespace SpaceDorr.UI
{
    /// <summary>
    /// Membuat label 3D (TextMeshPro) selalu menghadap kamera aktif secara horizontal (upright Y-billboard).
    /// </summary>
    public class WorldLabelBillboard : MonoBehaviour
    {
        private Camera m_cachedCamera;

        private void LateUpdate()
        {
            if (m_cachedCamera == null)
            {
                m_cachedCamera = Camera.main;
                if (m_cachedCamera == null) return;
            }

            Vector3 dir = transform.position - m_cachedCamera.transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.0001f)
            {
                transform.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
            }
        }
    }
}
