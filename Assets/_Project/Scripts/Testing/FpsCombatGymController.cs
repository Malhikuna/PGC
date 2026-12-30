using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using SpaceDorr.Core;

namespace SpaceDorr.Testing
{
    /// <summary>
    /// Pengelola sesi untuk scene Gym_FPSCombat:
    /// melacak statistik Hits/Kills/Rolling DPS serta menyediakan hotkey reset target dan panel overlay.
    /// </summary>
    public class FpsCombatGymController : MonoBehaviour
    {
        private const float k_DpsWindowSeconds = 3.0f;

        private readonly Queue<(float time, float dmg)> m_damageEvents = new Queue<(float time, float dmg)>();
        private int m_totalHits;
        private int m_totalKills;
        private float m_lastDamage;
        private float m_rollingDamageSum;

        private GameObject m_overlayPanel;
        private TextMeshProUGUI m_statsText;
        private bool m_overlayVisible = true;
        private float m_nextUiRefreshTime;

        private void Start()
        {
            AudioManager.EnsureAudioManagerInScene();
            CombatDummyTarget.IsMovementPaused = false;
            CombatDummyTarget.OnDummyHit += HandleDummyHit;
            BuildOverlayUI();
            RefreshOverlayText();
        }

        private void OnDestroy()
        {
            CombatDummyTarget.OnDummyHit -= HandleDummyHit;
        }

        private void Update()
        {
            PruneOldDamageEvents();

            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.rKey.wasPressedThisFrame) ResetArena();
                if (kb.tKey.wasPressedThisFrame)
                {
                    CombatDummyTarget.IsMovementPaused = !CombatDummyTarget.IsMovementPaused;
                    RefreshOverlayText();
                }
                if (kb.f1Key.wasPressedThisFrame)
                {
                    m_overlayVisible = !m_overlayVisible;
                    if (m_overlayPanel != null) m_overlayPanel.SetActive(m_overlayVisible);
                }
            }

            if (m_overlayVisible && Time.unscaledTime >= m_nextUiRefreshTime)
            {
                m_nextUiRefreshTime = Time.unscaledTime + 0.12f;
                RefreshOverlayText();
            }
        }

        /// <summary>Mengembalikan seluruh target dummy, barel peledak, dan statistik DPS ke kondisi awal.</summary>
        public void ResetArena()
        {
            CombatDummyTarget[] dummies = FindObjectsByType<CombatDummyTarget>();
            for (int i = 0; i < dummies.Length; i++)
            {
                if (dummies[i] != null) dummies[i].ResetTarget();
            }

            ExplosiveGymBarrel[] barrels = FindObjectsByType<ExplosiveGymBarrel>();
            for (int i = 0; i < barrels.Length; i++)
            {
                if (barrels[i] != null) barrels[i].ResetBarrel();
            }

            m_totalHits = 0;
            m_totalKills = 0;
            m_lastDamage = 0f;
            m_rollingDamageSum = 0f;
            m_damageEvents.Clear();
            RefreshOverlayText();
        }

        private void HandleDummyHit(CombatDummyTarget target, float damageDealt, bool killed)
        {
            m_totalHits++;
            if (killed) m_totalKills++;
            m_lastDamage = damageDealt;

            m_damageEvents.Enqueue((Time.unscaledTime, damageDealt));
            m_rollingDamageSum += damageDealt;
        }

        private void PruneOldDamageEvents()
        {
            float cutoff = Time.unscaledTime - k_DpsWindowSeconds;
            while (m_damageEvents.Count > 0 && m_damageEvents.Peek().time < cutoff)
            {
                m_rollingDamageSum -= m_damageEvents.Dequeue().dmg;
            }
            if (m_rollingDamageSum < 0f) m_rollingDamageSum = 0f;
        }

        private void BuildOverlayUI()
        {
            GameObject canvasObj = new GameObject("Gym_FPS_Overlay_Canvas", typeof(Canvas), typeof(CanvasScaler));
            canvasObj.transform.SetParent(transform, false);

            Canvas canvas = canvasObj.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 60;

            CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);

            m_overlayPanel = new GameObject("Panel", typeof(RectTransform), typeof(Image));
            m_overlayPanel.transform.SetParent(canvasObj.transform, false);
            RectTransform panelRect = m_overlayPanel.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0f, 1f);
            panelRect.anchorMax = new Vector2(0f, 1f);
            panelRect.pivot = new Vector2(0f, 1f);
            panelRect.anchoredPosition = new Vector2(20f, -20f);
            panelRect.sizeDelta = new Vector2(310f, 178f);

            Image bg = m_overlayPanel.GetComponent<Image>();
            bg.color = new Color(0.05f, 0.07f, 0.11f, 0.72f);
            bg.raycastTarget = false;

            GameObject textObj = new GameObject("StatsText", typeof(RectTransform), typeof(TextMeshProUGUI));
            textObj.transform.SetParent(m_overlayPanel.transform, false);
            RectTransform textRect = textObj.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(14f, 12f);
            textRect.offsetMax = new Vector2(-14f, -12f);

            m_statsText = textObj.GetComponent<TextMeshProUGUI>();
            m_statsText.fontSize = 15f;
            m_statsText.color = new Color(0.90f, 0.95f, 1.0f, 0.95f);
            m_statsText.lineSpacing = 6f;
            m_statsText.raycastTarget = false;
        }

        private void RefreshOverlayText()
        {
            if (m_statsText == null) return;
            float dps = m_rollingDamageSum / k_DpsWindowSeconds;
            string moveState = CombatDummyTarget.IsMovementPaused ? "<color=#FFC857>PAUSED</color>" : "<color=#5EF2B8>ACTIVE</color>";

            m_statsText.text =
                "<b><color=#4DE8FF>GYM // FPS COMBAT</color></b>\n" +
                $"DPS (3s): <b>{dps:0.0}</b>   Last: <b>{m_lastDamage:0}</b>\n" +
                $"Hits: <b>{m_totalHits}</b>   Kills: <b>{m_totalKills}</b>\n" +
                $"Strafing: {moveState}\n" +
                "<color=#9FB2C7>[R] Reset Arena   [T] Pause Move\n[V] Toggle FPS/TPS   [F1] Hide UI</color>";
        }
    }
}
