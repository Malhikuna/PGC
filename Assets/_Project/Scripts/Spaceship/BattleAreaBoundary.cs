using SpaceDorr.Core;
using SpaceDorr.Spaceship;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using SpaceDorr.UI;
using UnityEngine.Serialization;

namespace SpaceDorr.Spaceship
{
    /// <summary>
    /// Smart Environment (Outer Space): Battle Area Boundary around the Asteroid Bastion (Slide 7 PDF).
    /// - Displays a pulsing crimson HUD warning when the player's ship flies past warningRadius (260m).
    /// - Applies a smooth Soft Auto-Return steering + pull-back when exceeding hardBoundaryRadius (310m)
    ///   so the player never gets lost in empty space without triggering an abrupt Game Over.
    /// </summary>
    public class BattleAreaBoundary : MonoBehaviour
    {
        public static BattleAreaBoundary Instance { get; private set; }

        [Header("Battle Area Radii (Meters from Asteroid Bastion)")]
        [Tooltip("Distance at which the HUD boundary warning starts flashing.")]
        [FormerlySerializedAs("warningRadius")]
        [SerializeField] private float m_warningRadius = 260f;
        [Tooltip("Maximum allowed distance before Soft Auto-Return steers the ship back.")]
        [FormerlySerializedAs("hardBoundaryRadius")]
        [SerializeField] private float m_hardBoundaryRadius = 310f;
        [Tooltip("Turn-back steering smoothness when outside hardBoundaryRadius.")]
        [FormerlySerializedAs("autoReturnTurnSpeed")]
        [SerializeField] private float m_autoReturnTurnSpeed = 3.2f;

        public float warningRadius { get => m_warningRadius; set => m_warningRadius = value; }
        public float hardBoundaryRadius { get => m_hardBoundaryRadius; set => m_hardBoundaryRadius = value; }
        public float autoReturnTurnSpeed { get => m_autoReturnTurnSpeed; set => m_autoReturnTurnSpeed = value; }


        private GameObject warningPanel;
        private TextMeshProUGUI warningTitleTMP;

        private static readonly Color CrimsonAlert = new Color(1.0f, 0.22f, 0.24f, 1.0f);
        private static readonly Color GoldAccent = new Color(1.0f, 0.686f, 0.0f, 1.0f);

        public static BattleAreaBoundary EnsureInScene()
        {
            if (Instance != null) return Instance;

            BattleAreaBoundary existing = FindAnyObjectByType<BattleAreaBoundary>();
            if (existing != null)
            {
                Instance = existing;
                return existing;
            }

            GameObject obj = new GameObject("BattleArea_Boundary");
            if (GameManager.Instance != null)
            {
                obj.transform.position = GameManager.Instance.stationCenterPosition;
            }
            return obj.AddComponent<BattleAreaBoundary>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void LateUpdate()
        {
            if (!Application.isPlaying) return;

            GameManager gm = GameManager.Instance;
            SpaceshipController ship = SpaceshipController.Instance;

            if (gm == null || ship == null || !ship.isPiloting || gm.IsGameOver || gm.IsPaused || gm.IsInDestructionSequence)
            {
                SetWarningVisible(false);
                return;
            }

            Vector3 center = gm.stationCenterPosition;
            float effectiveWarningRadius = warningRadius;
            float effectiveHardRadius = hardBoundaryRadius;

            // Center the Battle Area Sphere around the Asteroid when spherical gravity is active
            // so players can orbit freely around the entire asteroid (including its underside).
            if (AsteroidGravityField.Instance != null && AsteroidGravityField.Instance.gravityEnabled)
            {
                center = AsteroidGravityField.GetGravityCenter();
                float surfaceR = AsteroidGravityField.GetSurfaceRadius();
                effectiveWarningRadius = Mathf.Max(warningRadius, surfaceR + 155f);
                effectiveHardRadius = Mathf.Max(hardBoundaryRadius, surfaceR + 205f);
            }

            transform.position = center;

            Vector3 offset = ship.transform.position - center;
            float dist = offset.magnitude;

            if (dist <= effectiveWarningRadius)
            {
                SetWarningVisible(false);
                return;
            }

            // Player is outside warningRadius: display pulsing HUD warning
            EnsureWarningUI();
            SetWarningVisible(true);

            bool beyondHardLimit = dist >= effectiveHardRadius;
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * (beyondHardLimit ? 16f : 10f));

            if (warningTitleTMP != null)
            {
                warningTitleTMP.text = beyondHardLimit
                    ? $"RETURNING TO SECTOR  ·  {Mathf.RoundToInt(dist)}M"
                    : $"RETURN TO BATTLE AREA  ·  {Mathf.RoundToInt(dist)}M";
                warningTitleTMP.color = Color.Lerp(SpaceUITheme.DangerCrimson, SpaceUITheme.InkPrimary, pulse * 0.35f);
            }

            // Soft Auto-Return when exceeding hardBoundaryRadius
            if (beyondHardLimit)
            {
                Vector3 toCenter = (-offset).normalized;
                Vector3 localUp = AsteroidGravityField.GetUpAxis(ship.transform.position);
                Vector3 returnUp = Mathf.Abs(Vector3.Dot(toCenter, localUp)) < 0.92f ? localUp : ship.transform.up;
                Quaternion returnRot = Quaternion.LookRotation(toCenter, returnUp);
                ship.transform.rotation = Quaternion.Slerp(
                    ship.transform.rotation,
                    returnRot,
                    1f - Mathf.Exp(-autoReturnTurnSpeed * Time.deltaTime)
                );

                // Clamp smoothly just inside the hard boundary sphere and nudge inward
                float clampedDist = Mathf.Min(dist, effectiveHardRadius + 2f);
                ship.transform.position = center + offset.normalized * clampedDist + toCenter * (18f * Time.deltaTime);
            }
        }

        private void SetWarningVisible(bool visible)
        {
            if (warningPanel != null && warningPanel.activeSelf != visible)
            {
                warningPanel.SetActive(visible);
            }
        }

        private void EnsureWarningUI()
        {
            if (warningPanel != null) return;

            GameManager gm = GameManager.Instance;
            if (gm == null) return;
            if (gm.HudCanvas == null) gm.EnsureHUDElements();
            if (gm.HudCanvas == null) return;

            Transform canvasRoot = gm.HudCanvas.transform;
            Transform existing = canvasRoot.Find("BattleBoundary_WarningPanel");
            if (existing != null) Destroy(existing.gameObject);

            warningPanel = SpaceUITheme.CreateChamferPanel(
                canvasRoot, "BattleBoundary_WarningPanel",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -92f), new Vector2(330f, 36f),
                SpaceUITheme.DangerSurface, SpaceUITheme.DangerCrimson,
                out _, out _, usePill: true
            );

            warningTitleTMP = SpaceUITheme.CreateTMP(
                warningPanel.transform, "WarningTitleTMP", "RETURN TO BATTLE AREA", 11.5f, FontStyles.Bold, TextAlignmentOptions.Center,
                SpaceUITheme.DangerCrimson, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(-20f, 0f), 6f, useHeaderFont: true
            );

            warningPanel.SetActive(false);
        }

        private static Text CreateText(Transform parent, string name, Font font, string text, int size, FontStyle style, TextAnchor align, Color color, Vector2 pos, Vector2 delta)
        {
            GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Text));
            obj.transform.SetParent(parent, false);
            RectTransform rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = pos;
            rect.sizeDelta = delta;

            Text txt = obj.GetComponent<Text>();
            if (font != null) txt.font = font;
            txt.text = text;
            txt.fontSize = size;
            txt.fontStyle = style;
            txt.alignment = align;
            txt.color = color;
            txt.raycastTarget = false;
            return txt;
        }

        private void OnDrawGizmosSelected()
        {
            Vector3 center = GameManager.Instance != null ? GameManager.Instance.stationCenterPosition : transform.position;
            Gizmos.color = new Color(1.0f, 0.78f, 0.0f, 0.35f);
            Gizmos.DrawWireSphere(center, warningRadius);

            Gizmos.color = new Color(1.0f, 0.18f, 0.22f, 0.45f);
            Gizmos.DrawWireSphere(center, hardBoundaryRadius);
        }
    }
}
