using TMPro;
using UnityEngine;
using UnityEngine.UI;
using SpaceDorr.UI;
using SpaceDorr.Combat;

namespace SpaceDorr.Spaceship
{
    /// <summary>
    /// Bagian HUD telemetri bawah layar (HP Pilot, Hull, Kecepatan, Overdrive)
    /// serta rig pencahayaan dan api thruster pesawat untuk <see cref="SpaceshipController"/>.
    /// </summary>
    public partial class SpaceshipController
    {
        /// <summary>Membangun panel HUD bar HP karakter &amp; hull pesawat di bagian bawah layar.</summary>
        public void EnsureBottomHealthBarsUI()
        {
            GameObject existingCanvasObj = GameObject.Find("Gameplay_HealthHUD_Canvas");
            Canvas hudCanvas = existingCanvasObj != null ? existingCanvasObj.GetComponent<Canvas>() : null;

            if (hudCanvas == null)
            {
                existingCanvasObj = new GameObject("Gameplay_HealthHUD_Canvas");
                hudCanvas = existingCanvasObj.AddComponent<Canvas>();
                hudCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
                hudCanvas.sortingOrder = 50;

                CanvasScaler scaler = existingCanvasObj.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080);
                scaler.matchWidthOrHeight = 0.5f;
                existingCanvasObj.AddComponent<GraphicRaycaster>();
            }

            Transform oldPanel = existingCanvasObj.transform.Find("BottomHealthHUD_Panel");
            if (oldPanel != null) DestroyImmediate(oldPanel.gameObject);

            GameObject panelObj = new GameObject("BottomHealthHUD_Panel", typeof(RectTransform));
            panelObj.transform.SetParent(existingCanvasObj.transform, false);
            RectTransform panelRect = panelObj.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.5f, 0f);
            panelRect.anchorMax = new Vector2(0.5f, 0f);
            panelRect.pivot = new Vector2(0.5f, 0f);
            panelRect.anchoredPosition = new Vector2(0f, 26f);
            panelRect.sizeDelta = new Vector2(360f, 64f);

            m_charHudBarPanel = new GameObject("CharacterHealth_Panel", typeof(RectTransform));
            m_charHudBarPanel.transform.SetParent(panelObj.transform, false);
            RectTransform cBarRect = m_charHudBarPanel.GetComponent<RectTransform>();
            cBarRect.anchorMin = new Vector2(0.5f, 0f);
            cBarRect.anchorMax = new Vector2(0.5f, 0f);
            cBarRect.pivot = new Vector2(0.5f, 0f);
            cBarRect.anchoredPosition = Vector2.zero;
            cBarRect.sizeDelta = new Vector2(220f, 22f);

            m_charHpValueTMP = SpaceUITheme.CreateTMP(
                m_charHudBarPanel.transform, "CharVal", "100", 10.5f, FontStyles.Bold, TextAlignmentOptions.MidlineLeft,
                SpaceUITheme.InkPrimary, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                Vector2.zero, new Vector2(0f, 14f), 2f, useHeaderFont: true
            );
            m_charHpFillImg = CreateSlimTelemetryBar(m_charHudBarPanel.transform, "CharBar", Vector2.zero, new Vector2(0f, 5f), SpaceUITheme.InkPrimary);

            m_shipHudBarPanel = new GameObject("SpaceshipHull_Panel", typeof(RectTransform));
            m_shipHudBarPanel.transform.SetParent(panelObj.transform, false);
            RectTransform sBarRect = m_shipHudBarPanel.GetComponent<RectTransform>();
            sBarRect.anchorMin = new Vector2(0.5f, 0f);
            sBarRect.anchorMax = new Vector2(0.5f, 0f);
            sBarRect.pivot = new Vector2(0.5f, 0f);
            sBarRect.anchoredPosition = Vector2.zero;
            sBarRect.sizeDelta = new Vector2(240f, 24f);

            m_shipHullValueTMP = SpaceUITheme.CreateTMP(
                m_shipHudBarPanel.transform, "ShipHpVal", "350", 11f, FontStyles.Bold, TextAlignmentOptions.MidlineLeft,
                SpaceUITheme.InkPrimary, new Vector2(0f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 1f),
                new Vector2(2f, 0f), new Vector2(0f, 15f), 2f, useHeaderFont: true
            );

            m_shipSpeedTMP = SpaceUITheme.CreateTMP(
                m_shipHudBarPanel.transform, "ShipSpeedVal", "0 M/S", 10.5f, FontStyles.Bold, TextAlignmentOptions.MidlineRight,
                SpaceUITheme.SoftCyan, new Vector2(0.5f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-2f, 0f), new Vector2(0f, 15f), 2f, useHeaderFont: true
            );

            m_shipHullFillImg = CreateSlimTelemetryBar(m_shipHudBarPanel.transform, "ShipBar", Vector2.zero, new Vector2(0f, 5f), SpaceUITheme.SoftCyan);
            m_shipOverdriveFillImg = CreateSlimTelemetryBar(m_shipHudBarPanel.transform, "OverdriveBar", new Vector2(0f, -6f), new Vector2(0f, 3f), SpaceUITheme.SoftCyan);

            // Bersihkan slider lama bila ada; tampilan digantikan oleh SpaceUITheme di atas.
            UpdateBottomHealthBarsUI();
        }

        /// <summary>Memperbarui isi angka dan lebar bar HP pilot, hull pesawat, kecepatan, dan Overdrive.</summary>
        public void UpdateBottomHealthBarsUI()
        {
            m_characterMaxHealth = Mathf.Max(1f, m_characterMaxHealth);
            m_characterCurrentHealth = Mathf.Clamp(m_characterCurrentHealth, 0f, m_characterMaxHealth);
            float charNorm = m_characterCurrentHealth / m_characterMaxHealth;

            bool showCharBar = !m_isPiloting && charNorm < 0.995f;
            if (m_charHudBarPanel != null)
            {
                if (m_charHudBarPanel.activeSelf != showCharBar) m_charHudBarPanel.SetActive(showCharBar);
                if (showCharBar)
                {
                    if (m_charHpFillImg != null)
                    {
                        m_charHpFillImg.fillAmount = charNorm;
                        m_charHpFillImg.color = charNorm < 0.35f ? SpaceUITheme.DangerCrimson : SpaceUITheme.InkPrimary;
                    }
                    if (m_charHpValueTMP != null) m_charHpValueTMP.text = $"{Mathf.CeilToInt(m_characterCurrentHealth)}";
                }
            }

            m_shipMaxHealth = Mathf.Max(1f, m_shipMaxHealth);
            m_shipCurrentHealth = Mathf.Clamp(m_shipCurrentHealth, 0f, m_shipMaxHealth);
            float shipNorm = m_shipCurrentHealth / m_shipMaxHealth;

            if (m_shipHudBarPanel != null)
            {
                if (m_shipHudBarPanel.activeSelf != m_isPiloting) m_shipHudBarPanel.SetActive(m_isPiloting);
                if (m_isPiloting)
                {
                    if (m_shipHullFillImg != null)
                    {
                        m_shipHullFillImg.fillAmount = shipNorm;
                        m_shipHullFillImg.color = shipNorm < 0.30f ? SpaceUITheme.DangerCrimson : SpaceUITheme.SoftCyan;
                    }
                    if (m_shipHullValueTMP != null) m_shipHullValueTMP.text = $"{Mathf.CeilToInt(m_shipCurrentHealth)}";
                    if (m_shipSpeedTMP != null) m_shipSpeedTMP.text = $"{Mathf.RoundToInt(Mathf.Abs(CurrentSpeed))} M/S";

                    if (m_shipOverdriveFillImg != null)
                    {
                        if (IsOverdriveActive)
                        {
                            m_shipOverdriveFillImg.fillAmount = OverdriveActiveNormalized;
                            m_shipOverdriveFillImg.color = new Color(0.82f, 0.98f, 1.0f, 1.0f);
                        }
                        else if (m_overdriveCooldownTimer > 0f)
                        {
                            m_shipOverdriveFillImg.fillAmount = OverdriveCooldownNormalized;
                            m_shipOverdriveFillImg.color = new Color(0.95f, 0.68f, 0.22f, 0.78f);
                        }
                        else
                        {
                            m_shipOverdriveFillImg.fillAmount = 1f;
                            m_shipOverdriveFillImg.color = SpaceUITheme.SoftCyan;
                        }
                    }
                }
            }
        }

        /// <summary>Memastikan rig lampu pesawat (key light, rim, headlight, thruster, muzzle flash) tersedia.</summary>
        public void EnsureShipLightingRig()
        {
            if (!m_enableShipLighting) return;

            Transform existingRig = transform.Find("Spaceship_LightingRig");
            if (existingRig == null) existingRig = transform.Find("StarSparrow_LightingRig");
            if (existingRig != null)
            {
                existingRig.name = "Spaceship_LightingRig";
                m_lightingRigRoot = existingRig;
            }
            else
            {
                GameObject rigObj = new GameObject("Spaceship_LightingRig");
                rigObj.transform.SetParent(transform, false);
                m_lightingRigRoot = rigObj.transform;
            }

            m_topKeyLight = GetOrCreateLight("Hull_TopKeyLight", LightType.Point, new Vector3(0f, 6.0f, 0.5f), Quaternion.identity, new Color(0.92f, 0.96f, 1.0f), m_hullKeyLightIntensity, 28f);
            m_frontRimLight = GetOrCreateLight("Hull_FrontFillLight", LightType.Point, new Vector3(0f, 2.2f, 5.8f), Quaternion.identity, new Color(0.75f, 0.88f, 1.0f), m_hullRimLightIntensity * 1.1f, 22f);
            m_bottomRimLight = GetOrCreateLight("Hull_BottomRimLight", LightType.Point, new Vector3(0f, -4.0f, -0.5f), Quaternion.identity, new Color(0.25f, 0.7f, 1.0f), m_hullRimLightIntensity, 24f);
            m_thrusterLight = GetOrCreateLight("Thruster_EngineGlow", LightType.Point, new Vector3(0f, -0.15f, -5.3f), Quaternion.identity, new Color(0.15f, 0.75f, 1.0f), m_thrusterBaseIntensity, 18f);
            m_leftHeadlight = GetOrCreateLight("Headlight_Left", LightType.Spot, new Vector3(-1.6f, -0.2f, 4.0f), Quaternion.Euler(4f, 0f, 0f), new Color(0.85f, 0.95f, 1.0f), 20f, 65f, 55f);
            m_rightHeadlight = GetOrCreateLight("Headlight_Right", LightType.Spot, new Vector3(1.6f, -0.2f, 4.0f), Quaternion.Euler(4f, 0f, 0f), new Color(0.85f, 0.95f, 1.0f), 20f, 65f, 55f);
            m_muzzleFlashLight = GetOrCreateLight("Weapon_MuzzleFlashLight", LightType.Point, new Vector3(0f, -1.0f, 3.2f), Quaternion.identity, new Color(0.25f, 0.85f, 1.0f), 0f, 22f);

            EnsureThrusterFlames();
        }

        private Light GetOrCreateLight(string lightName, LightType type, Vector3 localPos, Quaternion localRot, Color color, float intensity, float range, float spotAngle = 45f)
        {
            Transform child = m_lightingRigRoot.Find(lightName);
            GameObject lightObj = child != null ? child.gameObject : new GameObject(lightName);
            if (child == null) lightObj.transform.SetParent(m_lightingRigRoot, false);

            lightObj.transform.localPosition = localPos;
            lightObj.transform.localRotation = localRot;

            Light l = lightObj.GetComponent<Light>();
            if (l == null) l = lightObj.AddComponent<Light>();
            l.type = type;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            if (type == LightType.Spot)
            {
                l.spotAngle = spotAngle;
                l.innerSpotAngle = spotAngle * 0.6f;
            }
            l.shadows = LightShadows.None;
            return l;
        }

        private void EnsureThrusterFlames()
        {
            Vector3[] nozzlePositions = new Vector3[]
            {
                new Vector3(0f, 0.117f, -4.95f),
                new Vector3(0.36f, -0.486f, -4.90f),
                new Vector3(-0.36f, -0.486f, -4.90f)
            };
            float[] nozzleScales = new float[] { 0.36f, 0.24f, 0.24f };

            m_thrusterFlames = new Transform[3];
            for (int i = 0; i < 3; i++)
            {
                string flameName = "Thruster_Plume_" + i;
                Transform existing = m_lightingRigRoot.Find(flameName);
                if (existing == null)
                {
                    GameObject sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    sphere.name = flameName;
                    sphere.transform.SetParent(m_lightingRigRoot, false);
                    Collider col = sphere.GetComponent<Collider>();
                    if (col != null)
                    {
                        if (Application.isPlaying) Destroy(col);
                        else DestroyImmediate(col);
                    }

                    Renderer rend = sphere.GetComponent<Renderer>();
                    if (rend != null)
                    {
                        Shader unlitShader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
                        if (unlitShader != null)
                        {
                            Material flameMat = new Material(unlitShader) { color = new Color(0.2f, 0.85f, 1.0f, 1.0f) };
                            if (flameMat.HasProperty("_BaseColor")) flameMat.SetColor("_BaseColor", new Color(0.25f, 0.9f, 1.0f, 1f));
                            rend.sharedMaterial = flameMat;
                        }
                        rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                        rend.receiveShadows = false;
                    }
                    existing = sphere.transform;
                }

                existing.localPosition = nozzlePositions[i];
                float s = nozzleScales[i];
                existing.localScale = new Vector3(s, s, s * 2.2f);
                m_thrusterFlames[i] = existing;
            }
        }

        private void UpdateDynamicLightingAndThrusters(float dt)
        {
            if (m_topKeyLight != null) m_topKeyLight.intensity = m_hullKeyLightIntensity;
            if (m_bottomRimLight != null) m_bottomRimLight.intensity = m_hullRimLightIntensity;
            if (m_frontRimLight != null) m_frontRimLight.intensity = m_hullRimLightIntensity * 1.1f;

            float thrustFactor = m_isPiloting ? Mathf.Max(0.25f, CurrentThrottleInput) : 0.12f;
            float combinedPower = Mathf.Clamp01(thrustFactor * 0.7f + NormalizedSpeed * 0.3f);
            float flicker = 1f + Mathf.Sin(Time.time * 45f) * 0.06f;

            if (m_thrusterLight != null)
            {
                m_thrusterLight.intensity = Mathf.Lerp(m_thrusterBaseIntensity, m_thrusterBoostIntensity, combinedPower) * flicker;
                m_thrusterLight.color = Color.Lerp(new Color(0.15f, 0.65f, 1.0f), new Color(0.55f, 0.92f, 1.0f), combinedPower);
            }

            if (m_thrusterFlames != null)
            {
                float[] baseScales = new float[] { 0.36f, 0.24f, 0.24f };
                for (int i = 0; i < m_thrusterFlames.Length; i++)
                {
                    if (m_thrusterFlames[i] == null) continue;
                    float s = baseScales[i] * Mathf.Lerp(0.5f, 1.4f, combinedPower);
                    m_thrusterFlames[i].localScale = new Vector3(s, s, s * Mathf.Lerp(1.2f, 4.5f, combinedPower) * flicker);
                }
            }

            if (m_muzzleFlashLight != null && m_muzzleFlashIntensity > 0.01f)
            {
                m_muzzleFlashIntensity = Mathf.MoveTowards(m_muzzleFlashIntensity, 0f, 180f * dt);
                m_muzzleFlashLight.intensity = m_muzzleFlashIntensity;
            }
        }

        private static Image CreateSlimTelemetryBar(Transform parent, string name, Vector2 anchoredPos, Vector2 sizeDelta, Color fillColor)
        {
            GameObject trackObj = new GameObject(name + "_Track", typeof(RectTransform), typeof(Image));
            trackObj.transform.SetParent(parent, false);
            RectTransform trackRect = trackObj.GetComponent<RectTransform>();
            trackRect.anchorMin = new Vector2(0f, 0f);
            trackRect.anchorMax = new Vector2(1f, 0f);
            trackRect.pivot = new Vector2(0.5f, 0f);
            trackRect.anchoredPosition = anchoredPos;
            trackRect.sizeDelta = sizeDelta;
            Image trackImg = trackObj.GetComponent<Image>();
            trackImg.sprite = SpaceUITheme.ThinBarSprite;
            trackImg.type = Image.Type.Sliced;
            trackImg.color = SpaceUITheme.TrackDark;
            trackImg.raycastTarget = false;

            GameObject fillObj = new GameObject(name + "_Fill", typeof(RectTransform), typeof(Image));
            fillObj.transform.SetParent(trackObj.transform, false);
            RectTransform fillRect = fillObj.GetComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;
            Image fillImg = fillObj.GetComponent<Image>();
            fillImg.sprite = SpaceUITheme.ThinBarSprite;
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Horizontal;
            fillImg.fillOrigin = (int)Image.OriginHorizontal.Left;
            fillImg.fillAmount = 1f;
            fillImg.color = fillColor;
            fillImg.raycastTarget = false;
            return fillImg;
        }
    }
}
