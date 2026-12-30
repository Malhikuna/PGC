using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using SpaceDorr.Combat;
using SpaceDorr.Core;

namespace SpaceDorr.Testing
{
    /// <summary>
    /// Target dummy untuk pengujian combat FPS di Gym_FPSCombat.
    /// Mendukung 3 arketipe (Static, Strafing, Armored), world-space HP bar,
    /// hit-flash via MaterialPropertyBlock, wobble dampak, dan respawn otomatis.
    /// </summary>
    public class CombatDummyTarget : MonoBehaviour, IDamageable
    {
        public enum DummyArchetype
        {
            Static,
            Strafing,
            Armored
        }

        private static readonly int s_propBaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int s_propColor = Shader.PropertyToID("_Color");
        private static readonly int s_propEmissionColor = Shader.PropertyToID("_EmissionColor");

        /// <summary>Event statistik tembakan dummy (target, damageEfektif, apakahHancur).</summary>
        public static event Action<CombatDummyTarget, float, bool> OnDummyHit;

        /// <summary>Jika true, pergerakan dummy Strafing dihentikan sementara (hotkey T).</summary>
        public static bool IsMovementPaused { get; set; }

        [Header("Archetype & Health")]
        [SerializeField] private DummyArchetype m_archetype = DummyArchetype.Static;
        [SerializeField] private float m_maxHealth = 100f;
        [SerializeField] private float m_armorDamageMultiplier = 1f;
        [SerializeField] private float m_respawnDelay = 3.5f;

        [Header("Strafing Motion")]
        [SerializeField] private float m_strafeDistance = 4.5f;
        [SerializeField] private float m_strafeSpeed = 1.6f;

        [Header("Visual Feedback")]
        [SerializeField] private Renderer[] m_bodyRenderers;
        [SerializeField] private float m_hpBarHeightOffset = 2.35f;

        private float m_currentHealth;
        private bool m_isDead;
        private Vector3 m_spawnPosition;
        private Quaternion m_spawnRotation;
        private float m_strafePhase;
        private float m_hitFlashTimer;
        private float m_wobbleAngle;
        private float m_wobbleVelocity;
        private Coroutine m_respawnCoroutine;

        private Collider[] m_colliders;
        private MaterialPropertyBlock m_propBlock;
        private Color[] m_originalBaseColors;
        private Camera m_cachedMainCam;

        private GameObject m_hpCanvasObj;
        private Image m_hpFillImage;
        private TextMeshProUGUI m_hpLabelTmp;

        public DummyArchetype Archetype => m_archetype;
        public bool IsAlive => !m_isDead && m_currentHealth > 0f;

        /// <summary>Mengonfigurasi arketipe dan gerak dummy dari Editor scene builder.</summary>
        public void Configure(DummyArchetype archetype, float strafeDistance = 4.5f, float strafeSpeed = 1.6f)
        {
            m_archetype = archetype;
            m_strafeDistance = strafeDistance;
            m_strafeSpeed = strafeSpeed;

            switch (archetype)
            {
                case DummyArchetype.Armored:
                    m_maxHealth = 260f;
                    m_armorDamageMultiplier = 0.65f;
                    break;
                case DummyArchetype.Strafing:
                    m_maxHealth = 100f;
                    m_armorDamageMultiplier = 1f;
                    break;
                default:
                    m_maxHealth = 100f;
                    m_armorDamageMultiplier = 1f;
                    break;
            }
        }

        private void Awake()
        {
            m_spawnPosition = transform.position;
            m_spawnRotation = transform.rotation;
            m_currentHealth = m_maxHealth;
            m_colliders = GetComponentsInChildren<Collider>(true);
            m_propBlock = new MaterialPropertyBlock();

            if (m_bodyRenderers == null || m_bodyRenderers.Length == 0)
            {
                m_bodyRenderers = GetComponentsInChildren<Renderer>(true);
            }

            m_originalBaseColors = new Color[m_bodyRenderers.Length];
            for (int i = 0; i < m_bodyRenderers.Length; i++)
            {
                Renderer r = m_bodyRenderers[i];
                if (r == null || r.sharedMaterial == null)
                {
                    m_originalBaseColors[i] = Color.white;
                    continue;
                }

                if (r.sharedMaterial.HasProperty(s_propBaseColor))
                    m_originalBaseColors[i] = r.sharedMaterial.GetColor(s_propBaseColor);
                else if (r.sharedMaterial.HasProperty(s_propColor))
                    m_originalBaseColors[i] = r.sharedMaterial.GetColor(s_propColor);
                else
                    m_originalBaseColors[i] = Color.white;
            }
        }

        private void Start()
        {
            m_cachedMainCam = Camera.main;
            CreateWorldHealthBar();
            UpdateHealthBarUI();
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            if (m_isDead) return;

            if (m_archetype == DummyArchetype.Strafing && !IsMovementPaused)
            {
                m_strafePhase += dt * m_strafeSpeed;
                float offsetX = Mathf.Sin(m_strafePhase) * m_strafeDistance;
                transform.position = m_spawnPosition + (m_spawnRotation * Vector3.right) * offsetX;
            }

            // Redaman pegas wobble saat tertembak
            if (Mathf.Abs(m_wobbleAngle) > 0.01f || Mathf.Abs(m_wobbleVelocity) > 0.01f)
            {
                float accel = -m_wobbleAngle * 140f - m_wobbleVelocity * 14f;
                m_wobbleVelocity += accel * dt;
                m_wobbleAngle += m_wobbleVelocity * dt;
                transform.rotation = m_spawnRotation * Quaternion.Euler(m_wobbleAngle, 0f, 0f);
            }

            // Hit-flash singkat menggunakan MaterialPropertyBlock (tanpa duplikasi material)
            if (m_hitFlashTimer > 0f)
            {
                m_hitFlashTimer = Mathf.Max(0f, m_hitFlashTimer - dt);
                ApplyHitFlash(m_hitFlashTimer / 0.12f);
            }

            BillboardHealthBar();
        }

        public void TakeDamage(float amount, Vector3 hitPoint, Vector3 hitNormal, Transform attacker = null)
        {
            if (m_isDead || amount <= 0f) return;

            float effectiveDamage = amount * m_armorDamageMultiplier;
            m_currentHealth = Mathf.Max(0f, m_currentHealth - effectiveDamage);
            m_hitFlashTimer = 0.12f;
            m_wobbleVelocity = 195f;
            ApplyHitFlash(1f);

            bool killed = m_currentHealth <= 0f;
            UpdateHealthBarUI();
            OnDummyHit?.Invoke(this, effectiveDamage, killed);

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayAlienLaserImpact(hitPoint);
            }

            if (killed)
            {
                HandleDeath();
            }
        }

        /// <summary>Mengembalikan dummy ke posisi awal dengan HP penuh seketika.</summary>
        public void ResetTarget()
        {
            if (m_respawnCoroutine != null)
            {
                StopCoroutine(m_respawnCoroutine);
                m_respawnCoroutine = null;
            }

            m_isDead = false;
            m_currentHealth = m_maxHealth;
            m_strafePhase = 0f;
            m_hitFlashTimer = 0f;
            m_wobbleAngle = 0f;
            m_wobbleVelocity = 0f;
            transform.SetPositionAndRotation(m_spawnPosition, m_spawnRotation);

            ApplyHitFlash(0f);
            SetTargetActiveVisuals(true);
            UpdateHealthBarUI();
        }

        private void HandleDeath()
        {
            m_isDead = true;
            SetTargetActiveVisuals(false);

            SpaceshipExplosion.Spawn(transform.position + Vector3.up * 1.1f, 0.35f, true);

            if (m_respawnCoroutine != null) StopCoroutine(m_respawnCoroutine);
            m_respawnCoroutine = StartCoroutine(RespawnCoroutine());
        }

        private IEnumerator RespawnCoroutine()
        {
            yield return new WaitForSeconds(m_respawnDelay);
            m_respawnCoroutine = null;
            ResetTarget();
        }

        private void SetTargetActiveVisuals(bool visible)
        {
            for (int i = 0; i < m_bodyRenderers.Length; i++)
            {
                if (m_bodyRenderers[i] != null) m_bodyRenderers[i].enabled = visible;
            }
            for (int i = 0; i < m_colliders.Length; i++)
            {
                if (m_colliders[i] != null) m_colliders[i].enabled = visible;
            }
            if (m_hpCanvasObj != null) m_hpCanvasObj.SetActive(visible);
        }

        private void ApplyHitFlash(float intensity)
        {
            float t = Mathf.Clamp01(intensity);
            Color flashTint = m_archetype == DummyArchetype.Armored
                ? new Color(1.0f, 0.80f, 0.25f)
                : new Color(0.55f, 0.98f, 1.0f);

            for (int i = 0; i < m_bodyRenderers.Length; i++)
            {
                Renderer r = m_bodyRenderers[i];
                if (r == null) continue;

                r.GetPropertyBlock(m_propBlock);
                Color baseCol = i < m_originalBaseColors.Length ? m_originalBaseColors[i] : Color.white;
                Color tinted = Color.Lerp(baseCol, Color.white, t * 0.65f);
                m_propBlock.SetColor(s_propBaseColor, tinted);
                m_propBlock.SetColor(s_propColor, tinted);
                m_propBlock.SetColor(s_propEmissionColor, flashTint * (t * 2.2f));
                r.SetPropertyBlock(m_propBlock);
            }
        }

        private void CreateWorldHealthBar()
        {
            if (m_hpCanvasObj != null) return;

            m_hpCanvasObj = new GameObject("Dummy_HealthBar_Canvas", typeof(Canvas), typeof(CanvasScaler));
            m_hpCanvasObj.transform.SetParent(transform, false);
            m_hpCanvasObj.transform.localPosition = new Vector3(0f, m_hpBarHeightOffset, 0f);
            m_hpCanvasObj.transform.localScale = Vector3.one * 0.008f;

            Canvas canvas = m_hpCanvasObj.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            RectTransform canvasRect = m_hpCanvasObj.GetComponent<RectTransform>();
            canvasRect.sizeDelta = new Vector2(180f, 44f);

            // Latar belakang bar HP
            GameObject bgObj = new GameObject("BG", typeof(RectTransform), typeof(Image));
            bgObj.transform.SetParent(m_hpCanvasObj.transform, false);
            RectTransform bgRect = bgObj.GetComponent<RectTransform>();
            bgRect.anchorMin = new Vector2(0.05f, 0.12f);
            bgRect.anchorMax = new Vector2(0.95f, 0.44f);
            bgRect.offsetMin = Vector2.zero;
            bgRect.offsetMax = Vector2.zero;
            Image bgImg = bgObj.GetComponent<Image>();
            bgImg.color = new Color(0.04f, 0.06f, 0.09f, 0.85f);
            bgImg.raycastTarget = false;

            // Fill HP
            GameObject fillObj = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fillObj.transform.SetParent(bgObj.transform, false);
            RectTransform fillRect = fillObj.GetComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = new Vector2(2f, 2f);
            fillRect.offsetMax = new Vector2(-2f, -2f);
            m_hpFillImage = fillObj.GetComponent<Image>();
            m_hpFillImage.type = Image.Type.Filled;
            m_hpFillImage.fillMethod = Image.FillMethod.Horizontal;
            m_hpFillImage.color = GetArchetypeColor();
            m_hpFillImage.raycastTarget = false;

            // Label arketipe + angka HP
            GameObject labelObj = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            labelObj.transform.SetParent(m_hpCanvasObj.transform, false);
            RectTransform labelRect = labelObj.GetComponent<RectTransform>();
            labelRect.anchorMin = new Vector2(0f, 0.46f);
            labelRect.anchorMax = new Vector2(1f, 1f);
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;

            m_hpLabelTmp = labelObj.GetComponent<TextMeshProUGUI>();
            m_hpLabelTmp.fontSize = 18f;
            m_hpLabelTmp.alignment = TextAlignmentOptions.Center;
            m_hpLabelTmp.color = Color.white;
            m_hpLabelTmp.raycastTarget = false;
        }

        private void UpdateHealthBarUI()
        {
            if (m_hpFillImage != null)
            {
                m_hpFillImage.fillAmount = m_maxHealth > 0f ? Mathf.Clamp01(m_currentHealth / m_maxHealth) : 0f;
            }
            if (m_hpLabelTmp != null)
            {
                string tag = m_archetype.ToString().ToUpperInvariant();
                m_hpLabelTmp.text = $"{tag}  {Mathf.CeilToInt(m_currentHealth)}";
            }
        }

        private void BillboardHealthBar()
        {
            if (m_hpCanvasObj == null) return;
            if (m_cachedMainCam == null) m_cachedMainCam = Camera.main;
            if (m_cachedMainCam == null) return;

            Transform camTr = m_cachedMainCam.transform;
            m_hpCanvasObj.transform.rotation = Quaternion.LookRotation(m_hpCanvasObj.transform.position - camTr.position, Vector3.up);
        }

        private Color GetArchetypeColor()
        {
            switch (m_archetype)
            {
                case DummyArchetype.Armored: return new Color(1.0f, 0.72f, 0.16f, 0.96f);
                case DummyArchetype.Strafing: return new Color(0.22f, 0.85f, 1.0f, 0.96f);
                default: return new Color(0.28f, 0.96f, 0.72f, 0.96f);
            }
        }
    }
}
