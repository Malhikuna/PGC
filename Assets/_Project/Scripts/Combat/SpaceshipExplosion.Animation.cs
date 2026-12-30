using UnityEngine;

namespace SpaceDorr.Combat
{
    /// <summary>
    /// Logika animasi per-frame (flare, spikes, cloud cluster, shards, shockwave, light) untuk <see cref="SpaceshipExplosion"/>.
    /// </summary>
    public partial class SpaceshipExplosion
    {
        private void UpdateExplosionRig(float t, float dt)
        {
            Vector4 centerVec = new Vector4(m_explosionCenterWS.x, m_explosionCenterWS.y, m_explosionCenterWS.z, m_clusterRadiusWS);

            UpdateCoreFlash(t, centerVec);
            UpdateImpactSpikes(t, dt);

            UpdateShockwaveRing(
                m_primaryRingTransform,
                m_primaryRingRenderer,
                t,
                startDelay: 0.0f,
                duration: 0.45f,
                startRadius: 2.2f * m_scaleMultiplier,
                endRadius: 23.5f * m_scaleMultiplier,
                startCol: new Color(1.0f, 0.94f, 1.0f, 1.0f),
                midCol: new Color(1.0f, 0.20f, 0.92f, 0.92f),
                endCol: new Color(0.48f, 0.08f, 0.90f, 0.0f),
                peakIntensity: 2.9f
            );

            UpdateShockwaveRing(
                m_secondaryRingTransform,
                m_secondaryRingRenderer,
                t,
                startDelay: 0.028f,
                duration: 0.38f,
                startRadius: 1.8f * m_scaleMultiplier,
                endRadius: 17.5f * m_scaleMultiplier,
                startCol: new Color(0.86f, 0.98f, 1.0f, 0.92f),
                midCol: new Color(0.95f, 0.34f, 1.0f, 0.78f),
                endCol: new Color(0.42f, 0.12f, 0.92f, 0.0f),
                peakIntensity: 2.3f
            );

            UpdateSecondaryPop(t, dt);
            UpdateCloudCluster(t, dt, centerVec);
            UpdateDebrisShards(t, dt, centerVec);
            UpdateExplosionLight(t);
        }

        private void UpdateCoreFlash(float t, Vector4 centerVec)
        {
            if (m_coreFlashRenderer == null) return;

            const float k_FlashDur = 0.24f;
            if (t < k_FlashDur)
            {
                float f = t / k_FlashDur;
                float sizeCurve = f < 0.28f
                    ? Mathf.Lerp(0.42f, 1.28f, EaseOutExpo(f / 0.28f))
                    : Mathf.Lerp(1.28f, 1.55f, EaseOutQuad((f - 0.28f) / 0.72f));
                float dissolve = f < 0.20f ? 0f : Mathf.Clamp01((f - 0.20f) / 0.80f);

                m_coreFlashRenderer.enabled = true;
                m_coreFlashTransform.localScale = Vector3.one * (11.0f * m_scaleMultiplier * sizeCurve);

                m_sharedMpb.Clear();
                m_sharedMpb.SetVector(s_propPuffData, new Vector4(dissolve, f * 0.45f, 7.77f, Mathf.Lerp(1.45f, 0.35f, f)));
                m_sharedMpb.SetVector(s_propPuffStyle, new Vector4(0.28f, t * 4.5f, 1.15f, 2.15f));
                m_sharedMpb.SetVector(s_propExplosionCenter, centerVec);
                m_sharedMpb.SetFloat(s_propEdgeWidth, 0.16f);
                m_coreFlashRenderer.SetPropertyBlock(m_sharedMpb);
            }
            else if (m_coreFlashRenderer.enabled)
            {
                m_coreFlashRenderer.enabled = false;
            }
        }

        private void UpdateImpactSpikes(float t, float dt)
        {
            if (m_impactSpikesRenderer == null) return;

            const float k_SpikeDur = 0.21f;
            if (t < k_SpikeDur)
            {
                float f = t / k_SpikeDur;
                float expand = f < 0.36f
                    ? Mathf.Lerp(0.28f, 1.0f, EaseOutExpo(f / 0.36f))
                    : Mathf.Lerp(1.0f, 1.24f, (f - 0.36f) / 0.64f);
                float alpha = f < 0.22f ? 1.0f : Mathf.Pow(1f - ((f - 0.22f) / 0.78f), 1.45f);

                m_impactSpikesRenderer.enabled = true;
                m_impactSpikesTransform.localScale = Vector3.one * (18.5f * m_scaleMultiplier * expand);
                if (dt > 0f)
                {
                    m_impactSpikesTransform.Rotate(0f, 0f, 145f * dt, Space.Self);
                }

                m_sharedMpb.Clear();
                m_sharedMpb.SetColor(s_propColor, Color.Lerp(new Color(1.0f, 0.96f, 1.0f, alpha), new Color(1.0f, 0.24f, 0.94f, alpha), f));
                m_sharedMpb.SetFloat(s_propIntensity, Mathf.Lerp(3.1f, 1.2f, f));
                m_impactSpikesRenderer.SetPropertyBlock(m_sharedMpb);
            }
            else if (m_impactSpikesRenderer.enabled)
            {
                m_impactSpikesRenderer.enabled = false;
            }
        }

        private void UpdateSecondaryPop(float t, float dt)
        {
            if (m_secondaryPopRenderer == null) return;

            const float k_PopStart = 0.085f;
            const float k_PopDur = 0.18f;
            float popT = t - k_PopStart;
            if (popT >= 0f && popT < k_PopDur)
            {
                float f = popT / k_PopDur;
                float expand = f < 0.35f
                    ? Mathf.Lerp(0.20f, 1.0f, EaseOutExpo(f / 0.35f))
                    : Mathf.Lerp(1.0f, 1.25f, (f - 0.35f) / 0.65f);
                float alpha = Mathf.Pow(1f - f, 1.35f);

                m_secondaryPopRenderer.enabled = true;
                m_secondaryPopTransform.localScale = Vector3.one * (11.5f * m_scaleMultiplier * expand);
                if (dt > 0f)
                {
                    m_secondaryPopTransform.Rotate(0f, 0f, -180f * dt, Space.Self);
                }

                m_sharedMpb.Clear();
                m_sharedMpb.SetColor(s_propColor, Color.Lerp(new Color(1.0f, 0.92f, 1.0f, alpha), new Color(1.0f, 0.25f, 0.95f, alpha), f));
                m_sharedMpb.SetFloat(s_propIntensity, Mathf.Lerp(2.9f, 1.2f, f));
                m_secondaryPopRenderer.SetPropertyBlock(m_sharedMpb);
            }
            else if (m_secondaryPopRenderer.enabled)
            {
                m_secondaryPopRenderer.enabled = false;
            }
        }

        private void UpdateCloudCluster(float t, float dt, Vector4 centerVec)
        {
            if (m_cloudPuffs == null) return;

            for (int i = 0; i < m_cloudPuffs.Length; i++)
            {
                ref CloudPuff p = ref m_cloudPuffs[i];
                if (!p.active || p.renderer == null) continue;

                float localT = t - p.birthDelay;
                if (localT < 0f)
                {
                    if (p.renderer.enabled) p.renderer.enabled = false;
                    continue;
                }

                float age01 = localT / p.lifetime;
                if (age01 >= 1.0f)
                {
                    p.renderer.enabled = false;
                    p.active = false;
                    continue;
                }

                if (!p.renderer.enabled) p.renderer.enabled = true;

                float moveT = EaseOutExpo(Mathf.Clamp01(age01 * 1.35f));
                p.transform.localPosition = Vector3.LerpUnclamped(p.startOffset, p.endOffset, moveT);

                float scaleFactor;
                float popNorm = localT / p.popDuration;
                if (popNorm < 1.0f)
                {
                    scaleFactor = Mathf.Max(0.12f, EaseOutBack(popNorm));
                }
                else
                {
                    float settleT = Mathf.Clamp01((localT - p.popDuration) / Mathf.Max(0.05f, p.lifetime - p.popDuration));
                    scaleFactor = Mathf.Lerp(1.0f, 1.18f, EaseOutQuad(settleT));
                }

                float diam = p.peakDiameter * scaleFactor;
                if (p.peakStretch > 1.05f)
                {
                    float stretchAmt = Mathf.Lerp(p.peakStretch, 1.04f, EaseOutQuad(Mathf.Clamp01(age01 * 1.9f)));
                    float radialShrink = 1f / Mathf.Sqrt(stretchAmt);
                    p.transform.localScale = new Vector3(diam * radialShrink, diam * radialShrink, diam * stretchAmt);
                }
                else
                {
                    p.transform.localScale = Vector3.one * diam;
                }

                if (dt > 0f)
                {
                    float rotSlow = Mathf.Lerp(1.0f, 0.25f, age01);
                    if (p.peakStretch > 1.05f)
                    {
                        p.transform.Rotate(0f, 0f, p.angularVelocity.z * (dt * rotSlow), Space.Self);
                    }
                    else
                    {
                        p.transform.Rotate(p.angularVelocity * (dt * rotSlow), Space.Self);
                    }
                }

                float dissolve = 0f;
                if (age01 > p.dissolveStart)
                {
                    float dNorm = (age01 - p.dissolveStart) / Mathf.Max(0.05f, 1.0f - p.dissolveStart);
                    dissolve = Mathf.Pow(dNorm, 1.25f);
                }

                m_sharedMpb.Clear();
                m_sharedMpb.SetVector(s_propPuffData, new Vector4(dissolve, age01, p.seed, p.heatBias));
                m_sharedMpb.SetVector(s_propPuffStyle, new Vector4(p.wobbleAmp, localT * 1.65f, p.rimStrength, p.noiseScale));
                m_sharedMpb.SetVector(s_propExplosionCenter, centerVec);
                m_sharedMpb.SetFloat(s_propEdgeWidth, 0.115f);
                p.renderer.SetPropertyBlock(m_sharedMpb);
            }
        }

        private void UpdateDebrisShards(float t, float dt, Vector4 centerVec)
        {
            if (m_debrisShards == null) return;

            for (int i = 0; i < m_debrisShards.Length; i++)
            {
                ref DebrisShard s = ref m_debrisShards[i];
                if (!s.active || s.renderer == null) continue;

                float age01 = t / s.lifetime;
                if (age01 >= 1.0f)
                {
                    s.renderer.enabled = false;
                    if (s.trail != null) s.trail.emitting = false;
                    s.active = false;
                    continue;
                }

                if (dt > 0f)
                {
                    s.transform.localPosition += s.velocity * dt;
                    s.velocity *= Mathf.Exp(-s.drag * dt);
                    s.transform.Rotate(s.angularVelocity * dt, Space.Self);
                }

                float shrink = age01 > 0.72f ? Mathf.Lerp(1.0f, 0.12f, (age01 - 0.72f) / 0.28f) : 1.0f;
                s.transform.localScale = s.baseScale * shrink;

                float dissolve = age01 > 0.70f ? Mathf.Clamp01((age01 - 0.70f) / 0.30f) : 0f;
                float shardHeat = Mathf.Lerp(0.75f, -0.32f, EaseOutQuad(age01));

                m_sharedMpb.Clear();
                m_sharedMpb.SetVector(s_propPuffData, new Vector4(dissolve, age01, s.seed, shardHeat));
                // wobbleAmp = 0 menjaga sudut pecahan lambung tetap tajam
                m_sharedMpb.SetVector(s_propPuffStyle, new Vector4(0.0f, t * 1.2f, 1.15f, 4.2f));
                m_sharedMpb.SetVector(s_propExplosionCenter, centerVec);
                m_sharedMpb.SetFloat(s_propEdgeWidth, 0.14f);
                s.renderer.SetPropertyBlock(m_sharedMpb);
            }
        }

        private void UpdateExplosionLight(float t)
        {
            if (m_explosionLight == null) return;

            float lightT = Mathf.Clamp01(t / 0.95f);
            float baseDecay = Mathf.Pow(1f - lightT, 2.35f);
            float popBoost = Mathf.Exp(-Mathf.Pow((t - 0.088f) / 0.042f, 2f)) * 0.36f;
            m_explosionLight.intensity = 165f * m_scaleMultiplier * Mathf.Clamp01(baseDecay + popBoost);
            m_explosionLight.color = Color.Lerp(
                new Color(1.0f, 0.90f, 1.0f),
                new Color(0.86f, 0.14f, 1.0f),
                Mathf.Clamp01(lightT * 1.4f)
            );
        }

        private void UpdateShockwaveRing(
            Transform ringTransform,
            MeshRenderer ringRenderer,
            float t,
            float startDelay,
            float duration,
            float startRadius,
            float endRadius,
            Color startCol,
            Color midCol,
            Color endCol,
            float peakIntensity)
        {
            if (ringRenderer == null) return;

            float localT = t - startDelay;
            if (localT < 0f || localT >= duration)
            {
                if (ringRenderer.enabled) ringRenderer.enabled = false;
                return;
            }

            ringRenderer.enabled = true;
            float f = localT / duration;
            float radius = Mathf.Lerp(startRadius, endRadius, EaseOutQuart(f));
            ringTransform.localScale = new Vector3(radius, 1f, radius);

            Color c = f < 0.35f
                ? Color.Lerp(startCol, midCol, f / 0.35f)
                : Color.Lerp(midCol, endCol, (f - 0.35f) / 0.65f);

            m_sharedMpb.Clear();
            m_sharedMpb.SetColor(s_propColor, c);
            m_sharedMpb.SetFloat(s_propIntensity, Mathf.Lerp(peakIntensity, 1.0f, f));
            ringRenderer.SetPropertyBlock(m_sharedMpb);
        }

        private static float EaseOutQuad(float x)
        {
            float inv = 1f - x;
            return 1f - inv * inv;
        }

        private static float EaseOutQuart(float x)
        {
            float inv = 1f - x;
            return 1f - inv * inv * inv * inv;
        }

        private static float EaseOutExpo(float x) => x >= 1f ? 1f : 1f - Mathf.Pow(2f, -10f * x);

        private static float EaseOutBack(float x)
        {
            const float k_C1 = 1.85f;
            const float k_C3 = k_C1 + 1f;
            float inv = x - 1f;
            return 1f + k_C3 * inv * inv * inv + k_C1 * inv * inv;
        }
    }
}
