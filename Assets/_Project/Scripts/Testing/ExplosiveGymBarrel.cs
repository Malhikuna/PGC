using System.Collections;
using UnityEngine;
using SpaceDorr.Combat;
using SpaceDorr.Core;

namespace SpaceDorr.Testing
{
    /// <summary>
    /// Barel fisika peledak untuk pengujian splash damage, reaksi berantai, dan impulse di Gym_FPSCombat.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(Collider))]
    public class ExplosiveGymBarrel : MonoBehaviour, IDamageable
    {
        private static readonly int s_propEmissionColor = Shader.PropertyToID("_EmissionColor");

        [SerializeField] private float m_maxHealth = 45f;
        [SerializeField] private float m_explosionRadius = 7.5f;
        [SerializeField] private float m_explosionDamage = 120f;
        [SerializeField] private float m_explosionForce = 18f;
        [SerializeField] private float m_respawnDelay = 6f;

        private float m_currentHealth;
        private bool m_exploded;
        private float m_flashTimer;
        private Vector3 m_spawnPosition;
        private Quaternion m_spawnRotation;

        private Rigidbody m_rb;
        private Renderer[] m_renderers;
        private Collider[] m_colliders;
        private MaterialPropertyBlock m_propBlock;
        private Coroutine m_respawnCoroutine;

        public bool IsAlive => !m_exploded && m_currentHealth > 0f;

        private void Awake()
        {
            m_rb = GetComponent<Rigidbody>();
            m_renderers = GetComponentsInChildren<Renderer>(true);
            m_colliders = GetComponentsInChildren<Collider>(true);
            m_propBlock = new MaterialPropertyBlock();
            m_spawnPosition = transform.position;
            m_spawnRotation = transform.rotation;
            m_currentHealth = m_maxHealth;
        }

        private void Update()
        {
            if (m_exploded || m_flashTimer <= 0f) return;
            m_flashTimer = Mathf.Max(0f, m_flashTimer - Time.deltaTime);
            ApplyFlash(m_flashTimer / 0.12f);
        }

        public void TakeDamage(float amount, Vector3 hitPoint, Vector3 hitNormal, Transform attacker = null)
        {
            if (m_exploded || amount <= 0f) return;

            m_currentHealth = Mathf.Max(0f, m_currentHealth - amount);
            m_flashTimer = 0.12f;
            ApplyFlash(1f);

            if (m_currentHealth <= 0f)
            {
                Detonate(attacker);
            }
        }

        /// <summary>Mengembalikan barel ke posisi semula dengan HP penuh.</summary>
        public void ResetBarrel()
        {
            if (m_respawnCoroutine != null)
            {
                StopCoroutine(m_respawnCoroutine);
                m_respawnCoroutine = null;
            }

            m_exploded = false;
            m_currentHealth = m_maxHealth;
            m_flashTimer = 0f;
            ApplyFlash(0f);

            transform.SetPositionAndRotation(m_spawnPosition, m_spawnRotation);
            if (m_rb != null)
            {
                m_rb.isKinematic = false;
                m_rb.linearVelocity = Vector3.zero;
                m_rb.angularVelocity = Vector3.zero;
            }

            SetActiveVisuals(true);
        }

        private void Detonate(Transform attacker)
        {
            if (m_exploded) return;
            m_exploded = true;

            Vector3 origin = transform.position;
            SetActiveVisuals(false);
            if (m_rb != null) m_rb.isKinematic = true;

            SpaceshipExplosion.Spawn(origin + Vector3.up * 0.5f, 0.85f, false);

            Collider[] hits = Physics.OverlapSphere(origin, m_explosionRadius, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits.Length; i++)
            {
                Collider col = hits[i];
                if (col == null || col.transform.IsChildOf(transform)) continue;

                IDamageable target = col.GetComponentInParent<IDamageable>();
                if (target != null && target.IsAlive)
                {
                    float dist = Vector3.Distance(origin, col.bounds.center);
                    float falloff = Mathf.Clamp01(1f - (dist / m_explosionRadius) * 0.65f);
                    Vector3 hitDir = (col.bounds.center - origin).normalized;
                    target.TakeDamage(m_explosionDamage * falloff, col.bounds.center, -hitDir, attacker);
                }

                Rigidbody otherRb = col.attachedRigidbody;
                if (otherRb != null && !otherRb.isKinematic)
                {
                    otherRb.AddExplosionForce(m_explosionForce, origin, m_explosionRadius, 0.9f, ForceMode.Impulse);
                }
            }

            if (m_respawnCoroutine != null) StopCoroutine(m_respawnCoroutine);
            m_respawnCoroutine = StartCoroutine(RespawnCoroutine());
        }

        private IEnumerator RespawnCoroutine()
        {
            yield return new WaitForSeconds(m_respawnDelay);
            m_respawnCoroutine = null;
            ResetBarrel();
        }

        private void SetActiveVisuals(bool visible)
        {
            for (int i = 0; i < m_renderers.Length; i++)
            {
                if (m_renderers[i] != null) m_renderers[i].enabled = visible;
            }
            for (int i = 0; i < m_colliders.Length; i++)
            {
                if (m_colliders[i] != null) m_colliders[i].enabled = visible;
            }
        }

        private void ApplyFlash(float intensity)
        {
            Color emit = new Color(1.0f, 0.42f, 0.08f) * (Mathf.Clamp01(intensity) * 2.5f);
            for (int i = 0; i < m_renderers.Length; i++)
            {
                Renderer r = m_renderers[i];
                if (r == null) continue;
                r.GetPropertyBlock(m_propBlock);
                m_propBlock.SetColor(s_propEmissionColor, emit);
                r.SetPropertyBlock(m_propBlock);
            }
        }
    }
}
