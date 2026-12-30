using SpaceDorr.Spaceship;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using SpaceDorr.UI;

namespace SpaceDorr.Core
{
    /// <summary>
    /// Bagian partial class GameManager untuk membangun dan memperbarui HUD gameplay:
    /// ring perisai stasiun, penghitung Scrap, bar HP musuh terkunci, reticle layar,
    /// timer/banner wave, dan prompt skip intermission.
    /// </summary>
    public partial class GameManager
    {
        // =====================================================================
        // PUBLIC API — PEMBUATAN HUD
        // =====================================================================

        /// <summary>Memastikan canvas HUD dan seluruh panel menu gameplay sudah terbentuk.</summary>
        public void EnsureHUDElements()
        {
            EnsureProceduralSprites();
            EnsureModernMenuAssetsLoaded();

            GameObject canvasObj = GameObject.Find("Gameplay_HealthHUD_Canvas");
            if (canvasObj != null)
            {
                m_hudCanvas = canvasObj.GetComponent<Canvas>();
            }

            if (m_hudCanvas == null)
            {
                canvasObj = new GameObject("Gameplay_HealthHUD_Canvas");
                m_hudCanvas = canvasObj.AddComponent<Canvas>();
                m_hudCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
                m_hudCanvas.sortingOrder = 50;

                CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080);
                scaler.matchWidthOrHeight = 0.5f;

                canvasObj.AddComponent<GraphicRaycaster>();
            }

            Font uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (uiFont == null) uiFont = Resources.GetBuiltinResource<Font>("Arial.ttf");

            // 1. Top-Left Circular Station Health Bar & Scrap Counter
            EnsureStationCircularHealthUI(m_hudCanvas.transform, uiFont);

            // 2. Top-Center Locked Enemy Health Bar & Screen-Space Target Lock Reticle
            EnsureLockedEnemyHealthUI(m_hudCanvas.transform, uiFont);

            // 3. Top-Center Wave Countdown & Alert Banner
            EnsureWaveCountdownBannerUI(m_hudCanvas.transform, uiFont);

            // 4. Bottom-Right Wave Skip Prompt
            EnsureWaveSkipPromptUI(m_hudCanvas.transform, uiFont);

            // 5. Pause Menu Overlay (3D Modern Menu UI)
            EnsurePauseMenuUI(m_hudCanvas.transform, uiFont);

            // 6. Game Over Menu Overlay (3D Modern Menu UI)
            EnsureGameOverUI(m_hudCanvas.transform, uiFont);
        }

        // =====================================================================
        // PRIVATE HELPERS — KONSTRUKSI ELEMEN HUD
        // =====================================================================

        private void EnsureStationCircularHealthUI(Transform canvasRoot, Font uiFont)
        {
            Transform oldPanel = canvasRoot.Find("StationCircularHealth_Panel");
            if (oldPanel != null) DestroyImmediate(oldPanel.gameObject);
            Transform oldScrap = canvasRoot.Find("ScrapCounter_Panel");
            if (oldScrap != null) DestroyImmediate(oldScrap.gameObject);

            // Klaster pojok kiri atas tanpa bingkai: [Shield Ring 96%]  ◆ 200
            GameObject cluster = new GameObject("StationCircularHealth_Panel", typeof(RectTransform));
            cluster.transform.SetParent(canvasRoot, false);
            RectTransform cRect = cluster.GetComponent<RectTransform>();
            cRect.anchorMin = new Vector2(0f, 1f);
            cRect.anchorMax = new Vector2(0f, 1f);
            cRect.pivot = new Vector2(0f, 1f);
            cRect.anchoredPosition = new Vector2(28f, -24f);
            cRect.sizeDelta = new Vector2(150f, 48f);

            GameObject ringHost = new GameObject("ShieldGauge", typeof(RectTransform));
            ringHost.transform.SetParent(cluster.transform, false);
            RectTransform ringHostRect = ringHost.GetComponent<RectTransform>();
            ringHostRect.anchorMin = new Vector2(0f, 0.5f);
            ringHostRect.anchorMax = new Vector2(0f, 0.5f);
            ringHostRect.pivot = new Vector2(0f, 0.5f);
            ringHostRect.anchoredPosition = Vector2.zero;
            ringHostRect.sizeDelta = new Vector2(46f, 46f);

            GameObject bgRingObj = new GameObject("Circle_BgRing", typeof(RectTransform), typeof(Image));
            bgRingObj.transform.SetParent(ringHost.transform, false);
            RectTransform bgRingRect = bgRingObj.GetComponent<RectTransform>();
            bgRingRect.anchorMin = Vector2.zero;
            bgRingRect.anchorMax = Vector2.one;
            bgRingRect.offsetMin = Vector2.zero;
            bgRingRect.offsetMax = Vector2.zero;
            Image bgRingImg = bgRingObj.GetComponent<Image>();
            bgRingImg.sprite = SpaceUITheme.PrecisionRingSprite;
            bgRingImg.color = new Color(1f, 1f, 1f, 0.14f);
            bgRingImg.raycastTarget = false;

            GameObject fillRingObj = new GameObject("Circle_RadialFill", typeof(RectTransform), typeof(Image));
            fillRingObj.transform.SetParent(ringHost.transform, false);
            RectTransform fillRingRect = fillRingObj.GetComponent<RectTransform>();
            fillRingRect.anchorMin = Vector2.zero;
            fillRingRect.anchorMax = Vector2.one;
            fillRingRect.offsetMin = Vector2.zero;
            fillRingRect.offsetMax = Vector2.zero;
            m_stationRadialFillImage = fillRingObj.GetComponent<Image>();
            m_stationRadialFillImage.sprite = SpaceUITheme.PrecisionRingSprite;
            m_stationRadialFillImage.type = Image.Type.Filled;
            m_stationRadialFillImage.fillMethod = Image.FillMethod.Radial360;
            m_stationRadialFillImage.fillOrigin = (int)Image.Origin360.Top;
            m_stationRadialFillImage.fillClockwise = true;
            m_stationRadialFillImage.fillAmount = 1f;
            m_stationRadialFillImage.color = SpaceUITheme.SoftCyan;
            m_stationRadialFillImage.raycastTarget = false;

            m_stationPercentTMP = SpaceUITheme.CreateTMP(
                ringHost.transform, "Station_PercentTMP", "100", 12f, FontStyles.Bold, TextAlignmentOptions.Center,
                SpaceUITheme.InkPrimary, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero, 0f, useHeaderFont: true
            );

            // Ikon berlian Scrap minimal + angka tanpa label redundan
            GameObject diamond = new GameObject("ScrapDiamond", typeof(RectTransform), typeof(Image));
            diamond.transform.SetParent(cluster.transform, false);
            RectTransform dRect = diamond.GetComponent<RectTransform>();
            dRect.anchorMin = new Vector2(0f, 0.5f);
            dRect.anchorMax = new Vector2(0f, 0.5f);
            dRect.pivot = new Vector2(0.5f, 0.5f);
            dRect.anchoredPosition = new Vector2(66f, 0f);
            dRect.sizeDelta = new Vector2(8f, 8f);
            dRect.localRotation = Quaternion.Euler(0f, 0f, 45f);
            Image dImg = diamond.GetComponent<Image>();
            dImg.color = SpaceUITheme.SoftCyan;
            dImg.raycastTarget = false;

            m_scrapValueTMP = SpaceUITheme.CreateTMP(
                cluster.transform, "Scrap_ValueTMP", $"{CurrentScrap}", 15f, FontStyles.Bold, TextAlignmentOptions.MidlineLeft,
                SpaceUITheme.InkPrimary, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(78f, 0f), new Vector2(70f, 24f), 2f, useHeaderFont: true
            );

            m_stationStatusTMP = null;
        }

        private void EnsureLockedEnemyHealthUI(Transform canvasRoot, Font uiFont)
        {
            Transform oldLocked = canvasRoot.Find("LockedEnemyHealth_Panel");
            if (oldLocked != null) DestroyImmediate(oldLocked.gameObject);

            m_lockedEnemyTopPanel = new GameObject("LockedEnemyHealth_Panel", typeof(RectTransform));
            m_lockedEnemyTopPanel.transform.SetParent(canvasRoot, false);
            RectTransform panelRect = m_lockedEnemyTopPanel.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.5f, 1f);
            panelRect.anchorMax = new Vector2(0.5f, 1f);
            panelRect.pivot = new Vector2(0.5f, 1f);
            panelRect.anchoredPosition = new Vector2(0f, -20f);
            panelRect.sizeDelta = new Vector2(210f, 24f);

            m_lockedEnemyPctTMP = SpaceUITheme.CreateTMP(
                m_lockedEnemyTopPanel.transform, "LockedPct", "100%", 10.5f, FontStyles.Bold, TextAlignmentOptions.MidlineLeft,
                SpaceUITheme.DangerCrimson, new Vector2(0f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 1f),
                new Vector2(2f, 0f), new Vector2(0f, 15f), 2f, useHeaderFont: true
            );

            m_lockedEnemyDistTMP = SpaceUITheme.CreateTMP(
                m_lockedEnemyTopPanel.transform, "LockedDist", "120M", 10f, FontStyles.Bold, TextAlignmentOptions.MidlineRight,
                SpaceUITheme.InkSecondary, new Vector2(0.5f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-2f, 0f), new Vector2(0f, 15f), 2f, useHeaderFont: true
            );

            GameObject trackObj = new GameObject("Locked_Track", typeof(RectTransform), typeof(Image));
            trackObj.transform.SetParent(m_lockedEnemyTopPanel.transform, false);
            RectTransform tRect = trackObj.GetComponent<RectTransform>();
            tRect.anchorMin = new Vector2(0f, 0f);
            tRect.anchorMax = new Vector2(1f, 0f);
            tRect.pivot = new Vector2(0.5f, 0f);
            tRect.anchoredPosition = Vector2.zero;
            tRect.sizeDelta = new Vector2(0f, 5f);
            Image tImg = trackObj.GetComponent<Image>();
            tImg.sprite = SpaceUITheme.ThinBarSprite;
            tImg.type = Image.Type.Sliced;
            tImg.color = new Color(0.25f, 0.05f, 0.06f, 0.72f);
            tImg.raycastTarget = false;

            GameObject fillObj = new GameObject("Locked_Fill", typeof(RectTransform), typeof(Image));
            fillObj.transform.SetParent(trackObj.transform, false);
            RectTransform fRect = fillObj.GetComponent<RectTransform>();
            fRect.anchorMin = Vector2.zero;
            fRect.anchorMax = Vector2.one;
            fRect.offsetMin = Vector2.zero;
            fRect.offsetMax = Vector2.zero;
            m_lockedEnemyFillImg = fillObj.GetComponent<Image>();
            m_lockedEnemyFillImg.sprite = SpaceUITheme.ThinBarSprite;
            m_lockedEnemyFillImg.type = Image.Type.Filled;
            m_lockedEnemyFillImg.fillMethod = Image.FillMethod.Horizontal;
            m_lockedEnemyFillImg.fillOrigin = (int)Image.OriginHorizontal.Left;
            m_lockedEnemyFillImg.fillAmount = 1f;
            m_lockedEnemyFillImg.color = SpaceUITheme.DangerCrimson;
            m_lockedEnemyFillImg.raycastTarget = false;

            // Reticle bracket pengunci target di ruang layar 2D
            Transform oldRet = canvasRoot.Find("TargetLock_ScreenReticle");
            if (oldRet != null) DestroyImmediate(oldRet.gameObject);

            GameObject reticleObj = new GameObject("TargetLock_ScreenReticle", typeof(RectTransform), typeof(Image));
            reticleObj.transform.SetParent(canvasRoot, false);
            m_targetLockReticleRect = reticleObj.GetComponent<RectTransform>();
            m_targetLockReticleRect.anchorMin = new Vector2(0.5f, 0.5f);
            m_targetLockReticleRect.anchorMax = new Vector2(0.5f, 0.5f);
            m_targetLockReticleRect.pivot = new Vector2(0.5f, 0.5f);
            m_targetLockReticleRect.sizeDelta = new Vector2(56f, 56f);

            Image retImg = reticleObj.GetComponent<Image>();
            retImg.sprite = s_cachedReticleBracketSprite;
            retImg.color = SpaceUITheme.DangerCrimson;
            retImg.raycastTarget = false;

            m_targetLockReticleDistTMP = SpaceUITheme.CreateTMP(
                reticleObj.transform, "Reticle_DistTMP", "", 10f, FontStyles.Bold, TextAlignmentOptions.Center,
                SpaceUITheme.DangerCrimson, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 1f),
                new Vector2(0f, -6f), new Vector2(80f, 16f), 2f, useHeaderFont: true
            );

            if (!Application.isPlaying)
            {
                m_lockedEnemyTopPanel.SetActive(false);
                reticleObj.SetActive(false);
            }
        }

        private void EnsureWaveCountdownBannerUI(Transform canvasRoot, Font uiFont)
        {
            Transform teleTrans = canvasRoot.Find("MissionTelemetry_Panel");
            if (teleTrans != null) DestroyImmediate(teleTrans.gameObject);

            Transform oldBanner = canvasRoot.Find("WaveAlert_Banner");
            if (oldBanner != null) DestroyImmediate(oldBanner.gameObject);

            // Timer wave melayang tanpa bingkai (W1 + 01:33 + garis progres 2px)
            m_waveBannerPanel = new GameObject("WaveAlert_Banner", typeof(RectTransform));
            m_waveBannerPanel.transform.SetParent(canvasRoot, false);
            RectTransform bRect = m_waveBannerPanel.GetComponent<RectTransform>();
            bRect.anchorMin = new Vector2(0.5f, 1f);
            bRect.anchorMax = new Vector2(0.5f, 1f);
            bRect.pivot = new Vector2(0.5f, 1f);
            bRect.anchoredPosition = new Vector2(0f, -20f);
            bRect.sizeDelta = new Vector2(148f, 40f);

            m_waveBannerTitleTMP = SpaceUITheme.CreateTMP(
                m_waveBannerPanel.transform, "Banner_TitleTMP", "W1", 9.5f, FontStyles.Bold, TextAlignmentOptions.Center,
                SpaceUITheme.InkSecondary, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, 0f), new Vector2(0f, 14f), 6f, useHeaderFont: true
            );

            m_waveBannerTimerTMP = SpaceUITheme.CreateTMP(
                m_waveBannerPanel.transform, "Banner_TimerTMP", "10:00", 19f, FontStyles.Bold, TextAlignmentOptions.Center,
                SpaceUITheme.InkPrimary, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 5f), new Vector2(0f, 22f), 3f, useHeaderFont: true
            );

            GameObject trackObj = new GameObject("Banner_ProgressTrack", typeof(RectTransform), typeof(Image));
            trackObj.transform.SetParent(m_waveBannerPanel.transform, false);
            RectTransform trackRect = trackObj.GetComponent<RectTransform>();
            trackRect.anchorMin = new Vector2(0f, 0f);
            trackRect.anchorMax = new Vector2(1f, 0f);
            trackRect.pivot = new Vector2(0.5f, 0f);
            trackRect.anchoredPosition = Vector2.zero;
            trackRect.sizeDelta = new Vector2(-12f, 2f);
            Image trackImg = trackObj.GetComponent<Image>();
            trackImg.color = new Color(1f, 1f, 1f, 0.14f);
            trackImg.raycastTarget = false;

            GameObject fillObj = new GameObject("Banner_ProgressFill", typeof(RectTransform), typeof(Image));
            fillObj.transform.SetParent(trackObj.transform, false);
            RectTransform fillRect = fillObj.GetComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;

            m_waveBannerProgressFill = fillObj.GetComponent<Image>();
            m_waveBannerProgressFill.sprite = s_cachedSolidSprite;
            m_waveBannerProgressFill.type = Image.Type.Filled;
            m_waveBannerProgressFill.fillMethod = Image.FillMethod.Horizontal;
            m_waveBannerProgressFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            m_waveBannerProgressFill.fillAmount = 1f;
            m_waveBannerProgressFill.color = SpaceUITheme.SoftCyan;
            m_waveBannerProgressFill.raycastTarget = false;

            if (!Application.isPlaying)
            {
                m_waveBannerPanel.SetActive(false);
            }
        }

        private void EnsureWaveSkipPromptUI(Transform canvasRoot, Font uiFont)
        {
            Transform oldPrompt = canvasRoot.Find("WaveSkipPrompt_Panel");
            if (oldPrompt != null) DestroyImmediate(oldPrompt.gameObject);

            m_waveSkipPromptPanel = SpaceUITheme.CreateChamferPanel(
                canvasRoot, "WaveSkipPrompt_Panel",
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-26f, 24f), new Vector2(106f, 32f),
                SpaceUITheme.GlassSurface, SpaceUITheme.HairlineBorder,
                out _, out _, usePill: true
            );

            SpaceUITheme.CreateChamferPanel(
                m_waveSkipPromptPanel.transform, "SkipKeycap",
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(6f, 0f), new Vector2(30f, 20f),
                SpaceUITheme.SoftCyanDim, SpaceUITheme.SoftCyan,
                out _, out _, usePill: true
            );

            m_waveSkipKeyTMP = SpaceUITheme.CreateTMP(
                m_waveSkipPromptPanel.transform, "SkipKeyTMP", "→", 12f, FontStyles.Bold, TextAlignmentOptions.Center,
                SpaceUITheme.SoftCyan, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(6f, 0f), new Vector2(30f, 20f), 0f, useHeaderFont: true
            );

            m_waveSkipLabelTMP = SpaceUITheme.CreateTMP(
                m_waveSkipPromptPanel.transform, "SkipLabelTMP", "SKIP", 10.5f, FontStyles.Bold, TextAlignmentOptions.MidlineLeft,
                SpaceUITheme.InkPrimary, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(44f, 0f), new Vector2(-50f, 20f), 6f, useHeaderFont: true
            );

            if (!Application.isPlaying)
            {
                m_waveSkipPromptPanel.SetActive(false);
            }
        }

        // =====================================================================
        // PRIVATE HELPERS — PEMBARUAN HUD LANGSUNG
        // =====================================================================

        private void UpdateHUDElements()
        {
            if (m_hudCanvas == null) EnsureHUDElements();

            // 1. Perbarui gauge perisai stasiun & angka Scrap di pojok kiri atas
            float stationNorm = Mathf.Clamp01(m_stationCurrentHealth / Mathf.Max(1f, m_stationMaxHealth));
            if (m_stationRadialFillImage != null)
            {
                m_stationRadialFillImage.fillAmount = stationNorm;

                bool underAttack = (Time.time - m_lastStationHitTime < 1.2f);
                bool lowHealth = stationNorm < 0.35f;
                if (underAttack)
                {
                    float flash = 0.5f + 0.5f * Mathf.Sin(Time.time * 16f);
                    m_stationRadialFillImage.color = Color.Lerp(SpaceUITheme.DangerCrimson, SpaceUITheme.InkPrimary, flash * 0.35f);
                }
                else if (lowHealth)
                {
                    m_stationRadialFillImage.color = SpaceUITheme.DangerCrimson;
                }
                else
                {
                    m_stationRadialFillImage.color = SpaceUITheme.SoftCyan;
                }

                int pct = Mathf.CeilToInt(stationNorm * 100f);
                if (m_stationPercentTMP != null)
                {
                    m_stationPercentTMP.text = $"{pct}%";
                    m_stationPercentTMP.color = (underAttack || lowHealth) ? SpaceUITheme.DangerCrimson : SpaceUITheme.InkPrimary;
                }

                if (m_stationStatusTMP != null)
                {
                    m_stationStatusTMP.text = underAttack ? "SHIELD ALERT" : "STATION SHIELD";
                    m_stationStatusTMP.color = underAttack ? SpaceUITheme.DangerCrimson : SpaceUITheme.InkSecondary;
                }
            }

            if (m_scrapValueTMP != null)
            {
                m_scrapValueTMP.text = $"{CurrentScrap}";
            }

            // 2. Perbarui bar HP musuh yang terkunci & reticle pengunci di ruang layar
            EnemySpaceship lockedEnemy = (SpaceshipController.Instance != null) ? SpaceshipController.Instance.LockedEnemy : null;
            bool hasValidLock = (lockedEnemy != null && lockedEnemy.currentHealth > 0f && !IsGameOver && !IsPaused);

            if (m_lockedEnemyTopPanel != null)
            {
                if (m_lockedEnemyTopPanel.activeSelf != hasValidLock)
                {
                    m_lockedEnemyTopPanel.SetActive(hasValidLock);
                }

                if (hasValidLock)
                {
                    float hpNorm = Mathf.Clamp01(lockedEnemy.currentHealth / Mathf.Max(1f, lockedEnemy.maxHealth));
                    if (m_lockedEnemyFillImg != null) m_lockedEnemyFillImg.fillAmount = hpNorm;

                    float dist = Vector3.Distance(
                        SpaceshipController.Instance.transform.position,
                        lockedEnemy.transform.position
                    );
                    if (m_lockedEnemyPctTMP != null)
                    {
                        m_lockedEnemyPctTMP.text = $"{Mathf.CeilToInt(hpNorm * 100f)}%";
                    }
                    if (m_lockedEnemyDistTMP != null)
                    {
                        m_lockedEnemyDistTMP.text = $"{Mathf.RoundToInt(dist)}M";
                    }
                }
            }

            if (m_targetLockReticleRect != null)
            {
                Camera mainCam = Camera.main;
                if (hasValidLock && mainCam != null)
                {
                    Vector3 screenPos = mainCam.WorldToScreenPoint(lockedEnemy.transform.position);
                    if (screenPos.z > 0f)
                    {
                        if (!m_targetLockReticleRect.gameObject.activeSelf)
                            m_targetLockReticleRect.gameObject.SetActive(true);

                        m_targetLockReticleRect.position = new Vector3(screenPos.x, screenPos.y, 0f);
                        float pulse = 1f + Mathf.Sin(Time.time * 10f) * 0.06f;
                        m_targetLockReticleRect.localScale = new Vector3(pulse, pulse, 1f);

                        if (m_targetLockReticleDistTMP != null)
                        {
                            float dist = Vector3.Distance(mainCam.transform.position, lockedEnemy.transform.position);
                            m_targetLockReticleDistTMP.text = $"{Mathf.RoundToInt(dist)}M";
                        }
                    }
                    else
                    {
                        if (m_targetLockReticleRect.gameObject.activeSelf)
                            m_targetLockReticleRect.gameObject.SetActive(false);
                    }
                }
                else
                {
                    if (m_targetLockReticleRect.gameObject.activeSelf)
                        m_targetLockReticleRect.gameObject.SetActive(false);
                }
            }

            // 3. Perbarui timer wave di bagian tengah atas layar
            if (m_waveBannerPanel != null)
            {
                RectTransform bannerRect = m_waveBannerPanel.GetComponent<RectTransform>();
                if (bannerRect != null)
                {
                    // Turunkan posisi timer saat bar musuh terkunci muncul agar tidak saling bertumpuk.
                    bannerRect.anchoredPosition = hasValidLock ? new Vector2(0f, -52f) : new Vector2(0f, -20f);
                }

                if (m_waitingForNextWave)
                {
                    if (!m_waveBannerPanel.activeSelf) m_waveBannerPanel.SetActive(true);

                    float clampedTimer = Mathf.Max(0f, m_nextWaveCountdown);
                    int wholeSecs = Mathf.FloorToInt(clampedTimer);
                    int mins = Mathf.FloorToInt(clampedTimer / 60f);
                    int secs = Mathf.FloorToInt(clampedTimer % 60f);
                    int tenths = Mathf.FloorToInt((clampedTimer - wholeSecs) * 10f);

                    if (m_waveBannerTitleTMP != null)
                    {
                        m_waveBannerTitleTMP.text = $"W{m_currentWave + 1}";
                        m_waveBannerTitleTMP.color = SpaceUITheme.InkSecondary;
                    }

                    if (m_waveBannerTimerTMP != null)
                    {
                        m_waveBannerTimerTMP.text = mins > 0 ? $"{mins:00}:{secs:00}" : $"00:{secs:00}.{tenths}";
                        m_waveBannerTimerTMP.color = clampedTimer <= 5.0f
                            ? Color.Lerp(SpaceUITheme.InkPrimary, SpaceUITheme.DangerCrimson, 0.5f + 0.5f * Mathf.Sin(Time.time * 12f))
                            : SpaceUITheme.InkPrimary;
                    }

                    if (m_waveBannerProgressFill != null)
                    {
                        m_waveBannerProgressFill.fillAmount = Mathf.Clamp01(clampedTimer / Mathf.Max(0.1f, m_currentWaveTotalCountdown));
                        m_waveBannerProgressFill.color = clampedTimer <= 5.0f ? SpaceUITheme.DangerCrimson : SpaceUITheme.SoftCyan;
                    }
                }
                else if (m_waveInProgress && m_waveSpawnGraceTimer > 0f)
                {
                    if (!m_waveBannerPanel.activeSelf) m_waveBannerPanel.SetActive(true);

                    int wholeSecs = Mathf.CeilToInt(m_waveSpawnGraceTimer);
                    if (m_waveBannerTitleTMP != null)
                    {
                        m_waveBannerTitleTMP.text = $"W{m_currentWave}";
                        m_waveBannerTitleTMP.color = SpaceUITheme.SoftCyan;
                    }

                    if (m_waveBannerTimerTMP != null)
                    {
                        m_waveBannerTimerTMP.text = $"00:0{wholeSecs}";
                        m_waveBannerTimerTMP.color = SpaceUITheme.SoftCyan;
                    }

                    if (m_waveBannerProgressFill != null)
                    {
                        m_waveBannerProgressFill.fillAmount = Mathf.Clamp01(m_waveSpawnGraceTimer / Mathf.Max(0.1f, m_enemySpawnDelayAfterModeSwitch));
                        m_waveBannerProgressFill.color = SpaceUITheme.SoftCyan;
                    }
                }
                else if (m_waveInProgress)
                {
                    if (!m_waveBannerPanel.activeSelf) m_waveBannerPanel.SetActive(true);

                    int activeHostiles = EnemySpaceship.ActiveEnemies.Count;

                    if (m_waveRemainingDuration > 0f)
                    {
                        int mins = Mathf.FloorToInt(m_waveRemainingDuration / 60f);
                        int secs = Mathf.FloorToInt(m_waveRemainingDuration % 60f);

                        if (m_waveBannerTitleTMP != null)
                        {
                            m_waveBannerTitleTMP.text = $"W{m_currentWave}  ·  {activeHostiles}";
                            m_waveBannerTitleTMP.color = SpaceUITheme.InkSecondary;
                        }

                        if (m_waveBannerTimerTMP != null)
                        {
                            m_waveBannerTimerTMP.text = $"{mins:00}:{secs:00}";
                            m_waveBannerTimerTMP.color = SpaceUITheme.InkPrimary;
                        }

                        if (m_waveBannerProgressFill != null)
                        {
                            m_waveBannerProgressFill.fillAmount = Mathf.Clamp01(m_waveRemainingDuration / Mathf.Max(1f, m_waveDuration));
                            m_waveBannerProgressFill.color = SpaceUITheme.SoftCyan;
                        }
                    }
                    else
                    {
                        if (m_waveBannerTitleTMP != null)
                        {
                            m_waveBannerTitleTMP.text = $"W{m_currentWave}";
                            m_waveBannerTitleTMP.color = SpaceUITheme.DangerCrimson;
                        }

                        if (m_waveBannerTimerTMP != null)
                        {
                            m_waveBannerTimerTMP.text = $"{activeHostiles} LEFT";
                            m_waveBannerTimerTMP.color = Color.Lerp(SpaceUITheme.InkPrimary, SpaceUITheme.DangerCrimson, 0.5f + 0.5f * Mathf.Sin(Time.time * 10f));
                        }

                        if (m_waveBannerProgressFill != null)
                        {
                            m_waveBannerProgressFill.fillAmount = Mathf.Clamp01(activeHostiles / (float)Mathf.Max(1, m_currentWaveMaxActiveEnemies));
                            m_waveBannerProgressFill.color = SpaceUITheme.DangerCrimson;
                        }
                    }
                }
                else
                {
                    if (m_waveBannerPanel.activeSelf)
                    {
                        m_waveBannerPanel.SetActive(false);
                    }
                }
            }

            // 4. Perbarui prompt skip jeda wave di pojok kanan bawah
            if (m_waveSkipPromptPanel != null)
            {
                bool shouldShow = m_waitingForNextWave && !IsPaused && !IsGameOver;
                if (m_waveSkipPromptPanel.activeSelf != shouldShow)
                {
                    m_waveSkipPromptPanel.SetActive(shouldShow);
                }
            }
        }

        private static void EnsureProceduralSprites()
        {
            if (s_cachedRingSprite == null)
            {
                int size = 128;
                Texture2D ringTex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                ringTex.wrapMode = TextureWrapMode.Clamp;
                float center = (size - 1) * 0.5f;
                float outerRadius = size * 0.46f;
                float innerRadius = size * 0.33f;

                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float dx = x - center;
                        float dy = y - center;
                        float dist = Mathf.Sqrt(dx * dx + dy * dy);

                        float outerAlpha = Mathf.Clamp01((outerRadius - dist) / 1.5f);
                        float innerAlpha = Mathf.Clamp01((dist - innerRadius) / 1.5f);
                        ringTex.SetPixel(x, y, new Color(1f, 1f, 1f, outerAlpha * innerAlpha));
                    }
                }
                ringTex.Apply();
                s_cachedRingSprite = Sprite.Create(ringTex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            }

            if (s_cachedSolidSprite == null)
            {
                Texture2D solidTex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
                for (int y = 0; y < 4; y++)
                    for (int x = 0; x < 4; x++)
                        solidTex.SetPixel(x, y, Color.white);
                solidTex.Apply();
                s_cachedSolidSprite = Sprite.Create(solidTex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 100f);
            }

            if (s_cachedReticleBracketSprite == null)
            {
                int size = 64;
                Texture2D retTex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                retTex.wrapMode = TextureWrapMode.Clamp;

                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        bool borderX = (x >= 2 && x <= 5) || (x >= size - 6 && x <= size - 3);
                        bool borderY = (y >= 2 && y <= 5) || (y >= size - 6 && y <= size - 3);
                        bool cornerX = (x <= 16) || (x >= size - 17);
                        bool cornerY = (y <= 16) || (y >= size - 17);

                        bool isBracket = (borderX && cornerY) || (borderY && cornerX);
                        retTex.SetPixel(x, y, isBracket ? Color.white : Color.clear);
                    }
                }
                retTex.Apply();
                s_cachedReticleBracketSprite = Sprite.Create(retTex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            }
        }
    }
}
