using UnityEngine;

namespace SpaceDorr.Player
{
    public partial class ThirdPersonCamera
    {
        public static ThirdPersonCamera ActiveInstance { get; private set; }

        private const float k_TerminalZoomInDuration = 0.42f;
        private const float k_TerminalZoomOutDuration = 0.34f;

        private bool m_terminalFocusActive;
        private float m_terminalZoomT;
        private Transform m_terminalRoot;
        private Vector3 m_terminalLocalScreenCenter;
        private Vector3 m_terminalLocalCamPos;
        private float m_terminalTargetFov = 42f;

        private Vector3 m_preTerminalPos;
        private Quaternion m_preTerminalRot;
        private float m_preTerminalFov = 68f;

        public bool IsTerminalFocusActive => m_terminalFocusActive || m_terminalZoomT > 0.001f;
        public float TerminalZoomProgress => m_terminalZoomT;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetTerminalFocusStatic()
        {
            ActiveInstance = null;
        }

        private void OnEnable()
        {
            ActiveInstance = this;
        }

        private void OnDisable()
        {
            if (ActiveInstance == this)
            {
                ActiveInstance = null;
            }
        }

        /// <summary>
        /// Memulai transisi zoom halus kamera menuju layar monitor fisik Management Terminal.
        /// </summary>
        public void EnterTerminalFocus(Transform terminalRoot, Vector3 localScreenCenter, Vector3 localCamPos, float targetFov = 42f)
        {
            if (terminalRoot == null) return;

            if (!m_terminalFocusActive && m_terminalZoomT <= 0.001f)
            {
                m_preTerminalPos = transform.position;
                m_preTerminalRot = transform.rotation;
                m_preTerminalFov = m_cam != null ? m_cam.fieldOfView : m_fpsBaseFOV;
            }

            m_terminalRoot = terminalRoot;
            m_terminalLocalScreenCenter = localScreenCenter;
            m_terminalLocalCamPos = localCamPos;
            m_terminalTargetFov = targetFov;
            m_terminalFocusActive = true;

            SetFpsWeaponVisible(false);
            SetFpsCrosshairVisible(false);
        }

        /// <summary>
        /// Mengembalikan kamera secara mulus dari layar monitor ke posisi mata pemain.
        /// </summary>
        public void ExitTerminalFocus()
        {
            m_terminalFocusActive = false;

            if (m_target != null && m_enableFirstPersonCharacter && !m_isSpaceshipMode)
            {
                m_preTerminalPos = m_target.position + Vector3.up * m_fpsEyeHeight;
                m_preTerminalRot = Quaternion.Euler(m_currentPitch, m_currentYaw, 0f);
                m_preTerminalFov = m_fpsBaseFOV;
            }
        }

        private void UpdateTerminalFocusCamera()
        {
            float dt = Time.unscaledDeltaTime;
            if (m_terminalFocusActive)
            {
                m_terminalZoomT = Mathf.MoveTowards(m_terminalZoomT, 1f, dt / k_TerminalZoomInDuration);
            }
            else
            {
                m_terminalZoomT = Mathf.MoveTowards(m_terminalZoomT, 0f, dt / k_TerminalZoomOutDuration);
            }

            if (m_terminalRoot == null)
            {
                m_terminalZoomT = 0f;
                m_terminalFocusActive = false;
                SetFpsWeaponVisible(m_enableFirstPersonCharacter && !m_isSpaceshipMode && m_showFpsWeaponViewmodel);
                SetFpsCrosshairVisible(m_enableFirstPersonCharacter && !m_isSpaceshipMode && m_showFpsCrosshairDot);
                return;
            }

            float s = m_terminalZoomT * m_terminalZoomT * (3f - 2f * m_terminalZoomT);
            Vector3 targetPos = m_terminalRoot.TransformPoint(m_terminalLocalCamPos);
            Vector3 lookPoint = m_terminalRoot.TransformPoint(m_terminalLocalScreenCenter);
            Vector3 dir = lookPoint - targetPos;
            Quaternion targetRot = dir.sqrMagnitude > 0.0001f
                ? Quaternion.LookRotation(dir.normalized, m_terminalRoot.up)
                : m_terminalRoot.rotation;

            transform.SetPositionAndRotation(
                Vector3.Lerp(m_preTerminalPos, targetPos, s),
                Quaternion.Slerp(m_preTerminalRot, targetRot, s));

            if (m_cam != null)
            {
                m_cam.fieldOfView = Mathf.Lerp(m_preTerminalFov, m_terminalTargetFov, s);
            }

            if (m_terminalZoomT > 0.02f)
            {
                SetFpsWeaponVisible(false);
                SetFpsCrosshairVisible(false);
            }
            else if (!m_terminalFocusActive)
            {
                m_terminalRoot = null;
                SetFpsWeaponVisible(m_enableFirstPersonCharacter && !m_isSpaceshipMode && m_showFpsWeaponViewmodel);
                SetFpsCrosshairVisible(m_enableFirstPersonCharacter && !m_isSpaceshipMode && m_showFpsCrosshairDot);
            }
        }
    }
}
