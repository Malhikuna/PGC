using SpaceDorr.Spaceship;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using SpaceDorr.UI;

namespace SpaceDorr.Core
{
    /// <summary>
    /// Bagian partial class GameManager untuk input, navigasi, pembangunan UI,
    /// dan pembaruan visual modal Pause serta Game Over bergaya 3D Modern Menu UI.
    /// </summary>
    public partial class GameManager
    {
        // =====================================================================
        // PUBLIC API — KONTROL PAUSE & TRANSISI MISI
        // =====================================================================

        /// <summary>Mengubah status pause antara berhenti sementara dan berjalan normal.</summary>
        public void TogglePause()
        {
            if (IsGameOver) return;

            if (IsPaused)
            {
                ResumeGame();
            }
            else
            {
                PauseGame();
            }
        }

        /// <summary>Menghentikan sementara gameplay dan menampilkan menu Pause.</summary>
        public void PauseGame()
        {
            if (IsGameOver || IsPaused) return;

            IsPaused = true;
            Time.timeScale = 0f;

            if (SpaceshipController.Instance != null)
            {
                SpaceshipController.Instance.StopRumble();
            }

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            m_selectedPauseButtonIndex = 0;
            EnsureHUDElements();

            if (m_pauseMenuPanel != null)
            {
                m_pauseMenuPanel.SetActive(true);
            }

            PlayUISound(m_modernWhooshSfx, 0.75f);
            UpdateMenuVisuals();
        }

        /// <summary>Melanjutkan kembali gameplay dan menyembunyikan menu Pause.</summary>
        public void ResumeGame()
        {
            if (!IsPaused) return;

            IsPaused = false;
            Time.timeScale = 1f;

            if (m_pauseMenuPanel != null)
            {
                m_pauseMenuPanel.SetActive(false);
            }

            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;

            PlayUISound(m_modernClickSfx, 0.8f);
        }

        /// <summary>Memuat ulang scene aktif dari awal dengan kondisi timeScale bersih.</summary>
        public void RestartMission()
        {
            Time.timeScale = 1f;
            IsPaused = false;
            IsGameOver = false;

            if (SpaceshipController.Instance != null)
            {
                SpaceshipController.Instance.StopRumble();
            }

            Scene activeScene = SceneManager.GetActiveScene();
            SceneManager.LoadScene(activeScene.buildIndex);
        }

        /// <summary>Keluar dari misi kembali ke MainMenu (atau menutup Play Mode / aplikasi bila tidak terdaftar).</summary>
        public void QuitMission()
        {
            Time.timeScale = 1f;
            Time.fixedDeltaTime = k_FixedDeltaBase;
            IsPaused = false;
            IsGameOver = false;
            IsInDestructionSequence = false;

            if (SpaceshipController.Instance != null)
            {
                SpaceshipController.Instance.StopRumble();
            }

            if (Application.CanStreamedLevelBeLoaded("MainMenu"))
            {
                SceneManager.LoadScene("MainMenu");
                return;
            }

#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // =====================================================================
        // PRIVATE HELPERS — INPUT & NAVIGASI MENU
        // =====================================================================

        private bool WasPauseTogglePressed()
        {
            if (Keyboard.current != null)
            {
                if (Keyboard.current.escapeKey.wasPressedThisFrame || Keyboard.current.pKey.wasPressedThisFrame)
                {
                    return true;
                }
            }

            if (Gamepad.current != null)
            {
                if (Gamepad.current.startButton.wasPressedThisFrame)
                {
                    return true;
                }
            }

            return false;
        }

        private void HandlePauseMenuInput()
        {
            // Tombol B pada gamepad juga berfungsi untuk melanjutkan misi.
            if (Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame)
            {
                ResumeGame();
                return;
            }

            int navDir = ReadMenuVerticalNavigation();
            if (navDir != 0)
            {
                m_selectedPauseButtonIndex = (m_selectedPauseButtonIndex + navDir + m_pauseButtons.Length) % m_pauseButtons.Length;
                PlayUISound(m_modernHoverSfx, 0.65f);
            }

            if (WasMenuConfirmPressed())
            {
                PlayUISound(m_modernClickSfx, 0.85f);
                if (m_selectedPauseButtonIndex == 0) ResumeGame();
                else if (m_selectedPauseButtonIndex == 1) RestartMission();
                else if (m_selectedPauseButtonIndex == 2) QuitMission();
            }
        }

        private void HandleGameOverMenuInput()
        {
            int navDir = ReadMenuVerticalNavigation();
            if (navDir != 0)
            {
                m_selectedGameOverButtonIndex = (m_selectedGameOverButtonIndex + navDir + m_gameOverButtons.Length) % m_gameOverButtons.Length;
                PlayUISound(m_modernHoverSfx, 0.65f);
            }

            if (WasMenuConfirmPressed() || (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame))
            {
                PlayUISound(m_modernClickSfx, 0.85f);
                if (m_selectedGameOverButtonIndex == 0) RestartMission();
                else if (m_selectedGameOverButtonIndex == 1) QuitMission();
            }
        }

        private int ReadMenuVerticalNavigation()
        {
            if (Time.unscaledTime - m_lastMenuNavUnscaledTime < k_MenuNavRepeatCooldown) return 0;

            int dir = 0;

            if (Gamepad.current != null)
            {
                if (Gamepad.current.dpad.down.wasPressedThisFrame || Gamepad.current.leftStick.ReadValue().y < -0.55f)
                    dir = 1;
                else if (Gamepad.current.dpad.up.wasPressedThisFrame || Gamepad.current.leftStick.ReadValue().y > 0.55f)
                    dir = -1;
            }

            if (Keyboard.current != null)
            {
                if (Keyboard.current.sKey.wasPressedThisFrame || Keyboard.current.downArrowKey.wasPressedThisFrame)
                    dir = 1;
                else if (Keyboard.current.wKey.wasPressedThisFrame || Keyboard.current.upArrowKey.wasPressedThisFrame)
                    dir = -1;
            }

            if (dir != 0)
            {
                m_lastMenuNavUnscaledTime = Time.unscaledTime;
            }

            return dir;
        }

        private bool WasMenuConfirmPressed()
        {
            if (Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame)
            {
                return true;
            }

            if (Keyboard.current != null && (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.numpadEnterKey.wasPressedThisFrame))
            {
                return true;
            }

            return false;
        }

        // =====================================================================
        // PRIVATE HELPERS — PEMBUATAN MODAL PAUSE & GAME OVER
        // =====================================================================

        private void EnsurePauseMenuUI(Transform canvasRoot, Font uiFont)
        {
            Transform pauseTrans = canvasRoot.Find("Pause_ModalPanel");
            if (pauseTrans != null)
            {
                m_pauseMenuPanel = pauseTrans.gameObject;
            }
            else
            {
                m_pauseMenuPanel = new GameObject("Pause_ModalPanel", typeof(RectTransform), typeof(Image));
                m_pauseMenuPanel.transform.SetParent(canvasRoot, false);
            }

            RectTransform overlayRect = m_pauseMenuPanel.GetComponent<RectTransform>();
            overlayRect.anchorMin = Vector2.zero;
            overlayRect.anchorMax = Vector2.one;
            overlayRect.offsetMin = Vector2.zero;
            overlayRect.offsetMax = Vector2.zero;

            Image overlayBg = m_pauseMenuPanel.GetComponent<Image>();
            overlayBg.sprite = s_cachedSolidSprite;
            overlayBg.color = new Color(0.02f, 0.03f, 0.05f, 0.80f);

            GameObject windowObj = GetOrCreateWindowFrame(
                m_pauseMenuPanel.transform,
                "Pause_ModernWindow",
                new Vector2(620f, 470f),
                new Color(0.09f, 0.11f, 0.15f, 0.96f),
                s_modernGoldAccent
            );

            GetOrCreateText(
                windowObj.transform,
                "Pause_Header",
                uiFont,
                "SYSTEM PAUSED",
                32,
                FontStyle.Bold,
                TextAnchor.MiddleCenter,
                Color.white,
                new Vector2(0f, 168f),
                new Vector2(540f, 46f)
            );

            CreateOrUpdateDivider(windowObj.transform, "Pause_Divider", new Vector2(0f, 134f), new Vector2(180f, 6f), s_modernGoldAccent);

            m_pauseStatusText = GetOrCreateText(
                windowObj.transform,
                "Pause_SubInfo",
                uiFont,
                "WAVE 1   |   STATION SHIELD: 100%   |   TIME: 00:00",
                15,
                FontStyle.Bold,
                TextAnchor.MiddleCenter,
                s_modernGoldAccent,
                new Vector2(0f, 102f),
                new Vector2(540f, 28f)
            );

            CreateOrUpdateModernButton(
                windowObj.transform,
                "Btn_Resume",
                "RESUME MISSION",
                uiFont,
                new Vector2(0f, 34f),
                new Vector2(350f, 56f),
                0,
                true,
                ResumeGame,
                out m_pauseButtons[0],
                out m_pauseButtonBgImages[0],
                out m_pauseButtonHighlights[0],
                out m_pauseButtonLabels[0]
            );

            CreateOrUpdateModernButton(
                windowObj.transform,
                "Btn_Restart",
                "RESTART MISSION",
                uiFont,
                new Vector2(0f, -36f),
                new Vector2(350f, 56f),
                1,
                true,
                RestartMission,
                out m_pauseButtons[1],
                out m_pauseButtonBgImages[1],
                out m_pauseButtonHighlights[1],
                out m_pauseButtonLabels[1]
            );

            CreateOrUpdateModernButton(
                windowObj.transform,
                "Btn_Quit",
                "EXIT MISSION",
                uiFont,
                new Vector2(0f, -106f),
                new Vector2(350f, 56f),
                2,
                true,
                QuitMission,
                out m_pauseButtons[2],
                out m_pauseButtonBgImages[2],
                out m_pauseButtonHighlights[2],
                out m_pauseButtonLabels[2]
            );

            m_pauseFooterHintText = GetOrCreateText(
                windowObj.transform,
                "Pause_FooterHint",
                uiFont,
                "[D-Pad / Stick] Navigate   |   [A] Confirm   |   [START / B] Resume",
                13,
                FontStyle.Bold,
                TextAnchor.MiddleCenter,
                new Color(0.75f, 0.82f, 0.90f, 0.9f),
                new Vector2(0f, -186f),
                new Vector2(560f, 26f)
            );

            if (!IsPaused)
            {
                m_pauseMenuPanel.SetActive(false);
            }
        }

        private void EnsureGameOverUI(Transform canvasRoot, Font uiFont)
        {
            Transform goTrans = canvasRoot.Find("GameOver_ModalPanel");
            if (goTrans != null)
            {
                m_gameOverPanel = goTrans.gameObject;
                // Bersihkan child lama bila sedang meng-upgrade dari versi non-ModernMenu.
                Transform legacyHeader = m_gameOverPanel.transform.Find("GameOver_Header");
                if (legacyHeader != null)
                {
                    for (int i = m_gameOverPanel.transform.childCount - 1; i >= 0; i--)
                    {
                        DestroyImmediate(m_gameOverPanel.transform.GetChild(i).gameObject);
                    }
                }
            }
            else
            {
                m_gameOverPanel = new GameObject("GameOver_ModalPanel", typeof(RectTransform), typeof(Image));
                m_gameOverPanel.transform.SetParent(canvasRoot, false);
            }

            RectTransform goRect = m_gameOverPanel.GetComponent<RectTransform>();
            goRect.anchorMin = Vector2.zero;
            goRect.anchorMax = Vector2.one;
            goRect.offsetMin = Vector2.zero;
            goRect.offsetMax = Vector2.zero;

            Image goBg = m_gameOverPanel.GetComponent<Image>();
            goBg.sprite = s_cachedSolidSprite;
            goBg.color = new Color(0.04f, 0.015f, 0.02f, 0.86f);

            GameObject windowObj = GetOrCreateWindowFrame(
                m_gameOverPanel.transform,
                "GameOver_ModernWindow",
                new Vector2(660f, 520f),
                new Color(0.11f, 0.07f, 0.08f, 0.96f),
                s_modernGoldAccent
            );

            GetOrCreateText(
                windowObj.transform,
                "GameOver_Header",
                uiFont,
                "MISSION FAILED",
                36,
                FontStyle.Bold,
                TextAnchor.MiddleCenter,
                s_modernCrimsonAccent,
                new Vector2(0f, 192f),
                new Vector2(580f, 48f)
            );

            m_gameOverReasonText = GetOrCreateText(
                windowObj.transform,
                "GameOver_Reason",
                uiFont,
                "SPACE STATION DESTROYED BY ENEMY FLEET",
                16,
                FontStyle.Bold,
                TextAnchor.MiddleCenter,
                s_modernGoldAccent,
                new Vector2(0f, 150f),
                new Vector2(580f, 28f)
            );

            CreateOrUpdateDivider(windowObj.transform, "GameOver_Divider", new Vector2(0f, 124f), new Vector2(220f, 6f), s_modernGoldAccent);

            Transform statsBoxTrans = windowObj.transform.Find("GameOver_StatsBox");
            GameObject statsBoxObj = statsBoxTrans != null
                ? statsBoxTrans.gameObject
                : new GameObject("GameOver_StatsBox", typeof(RectTransform), typeof(Image));
            if (statsBoxTrans == null) statsBoxObj.transform.SetParent(windowObj.transform, false);

            RectTransform statsBoxRect = statsBoxObj.GetComponent<RectTransform>();
            statsBoxRect.anchorMin = new Vector2(0.5f, 0.5f);
            statsBoxRect.anchorMax = new Vector2(0.5f, 0.5f);
            statsBoxRect.pivot = new Vector2(0.5f, 0.5f);
            statsBoxRect.anchoredPosition = new Vector2(0f, 48f);
            statsBoxRect.sizeDelta = new Vector2(460f, 108f);

            Image statsBoxImg = statsBoxObj.GetComponent<Image>();
            statsBoxImg.sprite = m_modernPanelFrameSprite != null ? m_modernPanelFrameSprite : s_cachedSolidSprite;
            statsBoxImg.color = new Color(0.05f, 0.07f, 0.11f, 0.88f);
            statsBoxImg.raycastTarget = false;

            m_gameOverStatsText = GetOrCreateText(
                statsBoxObj.transform,
                "GameOver_Stats",
                uiFont,
                "WAVES SURVIVED :  0\nENEMIES DESTROYED :  0\nSURVIVAL TIME :  00:00",
                17,
                FontStyle.Bold,
                TextAnchor.MiddleCenter,
                Color.white,
                Vector2.zero,
                new Vector2(430f, 94f)
            );

            CreateOrUpdateModernButton(
                windowObj.transform,
                "Btn_GameOverRestart",
                "RESTART MISSION",
                uiFont,
                new Vector2(0f, -64f),
                new Vector2(360f, 56f),
                0,
                false,
                RestartMission,
                out m_gameOverButtons[0],
                out m_gameOverButtonBgImages[0],
                out m_gameOverButtonHighlights[0],
                out m_gameOverButtonLabels[0]
            );

            CreateOrUpdateModernButton(
                windowObj.transform,
                "Btn_GameOverQuit",
                "EXIT MISSION",
                uiFont,
                new Vector2(0f, -134f),
                new Vector2(360f, 56f),
                1,
                false,
                QuitMission,
                out m_gameOverButtons[1],
                out m_gameOverButtonBgImages[1],
                out m_gameOverButtonHighlights[1],
                out m_gameOverButtonLabels[1]
            );

            m_gameOverFooterHintText = GetOrCreateText(
                windowObj.transform,
                "GameOver_FooterHint",
                uiFont,
                "[D-Pad / Stick] Navigate   |   [A] Confirm",
                13,
                FontStyle.Bold,
                TextAnchor.MiddleCenter,
                new Color(0.78f, 0.82f, 0.88f, 0.9f),
                new Vector2(0f, -212f),
                new Vector2(560f, 26f)
            );

            if (!IsGameOver)
            {
                m_gameOverPanel.SetActive(false);
            }
        }

        // =====================================================================
        // PRIVATE HELPERS — KOMPONEN UI 3D MODERN MENU
        // =====================================================================

        private GameObject GetOrCreateWindowFrame(
            Transform parent,
            string name,
            Vector2 size,
            Color backdropTint,
            Color accentColor)
        {
            Transform existing = parent.Find(name);
            GameObject winObj = existing != null ? existing.gameObject : new GameObject(name, typeof(RectTransform), typeof(Image));
            if (existing == null) winObj.transform.SetParent(parent, false);

            RectTransform winRect = winObj.GetComponent<RectTransform>();
            winRect.anchorMin = new Vector2(0.5f, 0.5f);
            winRect.anchorMax = new Vector2(0.5f, 0.5f);
            winRect.pivot = new Vector2(0.5f, 0.5f);
            winRect.anchoredPosition = Vector2.zero;
            winRect.sizeDelta = size;

            Image winBg = winObj.GetComponent<Image>();
            winBg.sprite = m_modernPanelBackdropSprite != null ? m_modernPanelBackdropSprite : s_cachedSolidSprite;
            winBg.color = backdropTint;

            Transform innerTrans = winObj.transform.Find("InnerFrame");
            GameObject innerObj = innerTrans != null ? innerTrans.gameObject : new GameObject("InnerFrame", typeof(RectTransform), typeof(Image));
            if (innerTrans == null) innerObj.transform.SetParent(winObj.transform, false);

            RectTransform innerRect = innerObj.GetComponent<RectTransform>();
            innerRect.anchorMin = Vector2.zero;
            innerRect.anchorMax = Vector2.one;
            innerRect.offsetMin = new Vector2(10f, 10f);
            innerRect.offsetMax = new Vector2(-10f, -10f);

            Image innerImg = innerObj.GetComponent<Image>();
            innerImg.sprite = m_modernPanelFrameSprite != null ? m_modernPanelFrameSprite : s_cachedSolidSprite;
            innerImg.color = new Color(0.14f, 0.16f, 0.22f, 0.65f);
            innerImg.raycastTarget = false;

            Transform glowTrans = winObj.transform.Find("HeaderGlow");
            GameObject glowObj = glowTrans != null ? glowTrans.gameObject : new GameObject("HeaderGlow", typeof(RectTransform), typeof(Image));
            if (glowTrans == null) glowObj.transform.SetParent(winObj.transform, false);

            RectTransform glowRect = glowObj.GetComponent<RectTransform>();
            glowRect.anchorMin = new Vector2(0.5f, 1f);
            glowRect.anchorMax = new Vector2(0.5f, 1f);
            glowRect.pivot = new Vector2(0.5f, 1f);
            glowRect.anchoredPosition = new Vector2(0f, -12f);
            glowRect.sizeDelta = new Vector2(size.x - 28f, 64f);

            Image glowImg = glowObj.GetComponent<Image>();
            glowImg.sprite = m_modernLoadingHighlightSprite != null ? m_modernLoadingHighlightSprite : s_cachedSolidSprite;
            glowImg.color = new Color(accentColor.r, accentColor.g, accentColor.b, 0.22f);
            glowImg.raycastTarget = false;

            float halfW = size.x * 0.5f - 24f;
            float halfH = size.y * 0.5f - 24f;
            CreateOrUpdateCornerDetail(winObj.transform, "Corner_BL", new Vector2(-halfW, -halfH), 42f, 0f, accentColor);
            CreateOrUpdateCornerDetail(winObj.transform, "Corner_TL", new Vector2(-halfW, halfH), 42f, -90f, accentColor);
            CreateOrUpdateCornerDetail(winObj.transform, "Corner_TR", new Vector2(halfW, halfH), 42f, 180f, accentColor);
            CreateOrUpdateCornerDetail(winObj.transform, "Corner_BR", new Vector2(halfW, -halfH), 42f, 90f, accentColor);

            return winObj;
        }

        private void CreateOrUpdateCornerDetail(
            Transform parent,
            string name,
            Vector2 anchoredPos,
            float size,
            float rotZ,
            Color color)
        {
            Transform existing = parent.Find(name);
            GameObject obj = existing != null ? existing.gameObject : new GameObject(name, typeof(RectTransform), typeof(Image));
            if (existing == null) obj.transform.SetParent(parent, false);

            RectTransform rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = new Vector2(size, size);
            rect.localRotation = Quaternion.Euler(0f, 0f, rotZ);

            Image img = obj.GetComponent<Image>();
            img.sprite = m_modernCornerDetailSprite != null ? m_modernCornerDetailSprite : s_cachedSolidSprite;
            img.color = color;
            img.raycastTarget = false;
        }

        private void CreateOrUpdateDivider(
            Transform parent,
            string name,
            Vector2 anchoredPos,
            Vector2 size,
            Color color)
        {
            Transform existing = parent.Find(name);
            GameObject obj = existing != null ? existing.gameObject : new GameObject(name, typeof(RectTransform), typeof(Image));
            if (existing == null) obj.transform.SetParent(parent, false);

            RectTransform rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = size;

            Image img = obj.GetComponent<Image>();
            img.sprite = m_modernDetailDividerSprite != null ? m_modernDetailDividerSprite : s_cachedSolidSprite;
            img.color = color;
            img.raycastTarget = false;
        }

        private void CreateOrUpdateModernButton(
            Transform parent,
            string name,
            string label,
            Font uiFont,
            Vector2 anchoredPos,
            Vector2 size,
            int buttonIndex,
            bool isPauseMenuButton,
            UnityEngine.Events.UnityAction onClickAction,
            out Button btnComp,
            out Image bgImg,
            out GameObject highlightObj,
            out Text labelText)
        {
            Transform existing = parent.Find(name);
            GameObject btnObj = existing != null ? existing.gameObject : new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            if (existing == null) btnObj.transform.SetParent(parent, false);

            RectTransform btnRect = btnObj.GetComponent<RectTransform>();
            btnRect.anchorMin = new Vector2(0.5f, 0.5f);
            btnRect.anchorMax = new Vector2(0.5f, 0.5f);
            btnRect.pivot = new Vector2(0.5f, 0.5f);
            btnRect.anchoredPosition = anchoredPos;
            btnRect.sizeDelta = size;

            bgImg = btnObj.GetComponent<Image>();
            bgImg.sprite = m_modernButtonNormalSprite != null ? m_modernButtonNormalSprite : s_cachedSolidSprite;
            bgImg.color = s_modernGoldAccent;

            Transform hlTrans = btnObj.transform.Find("SelectedHighlight");
            highlightObj = hlTrans != null ? hlTrans.gameObject : new GameObject("SelectedHighlight", typeof(RectTransform), typeof(Image));
            if (hlTrans == null) highlightObj.transform.SetParent(btnObj.transform, false);

            RectTransform hlRect = highlightObj.GetComponent<RectTransform>();
            hlRect.anchorMin = Vector2.zero;
            hlRect.anchorMax = Vector2.one;
            hlRect.offsetMin = new Vector2(3f, 3f);
            hlRect.offsetMax = new Vector2(-3f, -3f);

            Image hlImg = highlightObj.GetComponent<Image>();
            hlImg.sprite = m_modernButtonHighlightSprite != null ? m_modernButtonHighlightSprite : s_cachedSolidSprite;
            hlImg.color = new Color(1.0f, 0.686f, 0.0f, 0.32f);
            hlImg.raycastTarget = false;

            btnComp = btnObj.GetComponent<Button>();
            btnComp.targetGraphic = bgImg;
            if (m_modernButtonHoverSprite != null && m_modernButtonPressSprite != null)
            {
                btnComp.transition = Selectable.Transition.SpriteSwap;
                SpriteState st = new SpriteState
                {
                    highlightedSprite = m_modernButtonHoverSprite,
                    selectedSprite = m_modernButtonHoverSprite,
                    pressedSprite = m_modernButtonPressSprite
                };
                btnComp.spriteState = st;
            }

            btnComp.onClick.RemoveAllListeners();
            btnComp.onClick.AddListener(onClickAction);

            EventTrigger trigger = btnObj.GetComponent<EventTrigger>();
            if (trigger == null) trigger = btnObj.AddComponent<EventTrigger>();
            trigger.triggers.Clear();

            EventTrigger.Entry enterEntry = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            enterEntry.callback.AddListener((_) =>
            {
                if (isPauseMenuButton)
                {
                    if (m_selectedPauseButtonIndex != buttonIndex)
                    {
                        m_selectedPauseButtonIndex = buttonIndex;
                        PlayUISound(m_modernHoverSfx, 0.65f);
                    }
                }
                else
                {
                    if (m_selectedGameOverButtonIndex != buttonIndex)
                    {
                        m_selectedGameOverButtonIndex = buttonIndex;
                        PlayUISound(m_modernHoverSfx, 0.65f);
                    }
                }
            });
            trigger.triggers.Add(enterEntry);

            labelText = GetOrCreateText(
                btnObj.transform,
                "Label",
                uiFont,
                label,
                16,
                FontStyle.Bold,
                TextAnchor.MiddleCenter,
                Color.white,
                Vector2.zero,
                size - new Vector2(24f, 10f)
            );
        }

        private Text GetOrCreateText(
            Transform parent,
            string name,
            Font font,
            string defaultText,
            int fontSize,
            FontStyle style,
            TextAnchor alignment,
            Color color,
            Vector2 anchoredPos,
            Vector2 size)
        {
            Transform existing = parent.Find(name);
            GameObject txtObj = existing != null ? existing.gameObject : new GameObject(name, typeof(RectTransform), typeof(Text));
            if (existing == null) txtObj.transform.SetParent(parent, false);

            RectTransform rect = txtObj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = size;

            Text txt = txtObj.GetComponent<Text>();
            if (font != null) txt.font = font;
            txt.fontSize = fontSize;
            txt.fontStyle = style;
            txt.alignment = alignment;
            txt.color = color;
            if (existing == null) txt.text = defaultText;
            txt.raycastTarget = false;

            return txt;
        }

        private void UpdateMenuVisuals()
        {
            bool isGamepad = (SpaceshipController.Instance != null) ? SpaceshipController.Instance.isUsingGamepad : (Gamepad.current != null);

            if (IsPaused && m_pauseMenuPanel != null)
            {
                int mins = Mathf.FloorToInt(m_survivalTime / 60f);
                int secs = Mathf.FloorToInt(m_survivalTime % 60f);
                int shieldPct = Mathf.CeilToInt(Mathf.Clamp01(m_stationCurrentHealth / Mathf.Max(1f, m_stationMaxHealth)) * 100f);

                if (m_pauseStatusText != null)
                {
                    string waveLabel = m_currentWave == 0 ? "PRE-WAVE 1" : $"WAVE {m_currentWave}";
                    m_pauseStatusText.text = $"{waveLabel}   |   STATION SHIELD: {shieldPct}%   |   TIME: {mins:00}:{secs:00}";
                }

                if (m_pauseFooterHintText != null)
                {
                    m_pauseFooterHintText.text = isGamepad
                        ? "[D-Pad / Stick] Navigate   |   [A] Confirm   |   [START / B] Resume"
                        : "[W/S or Mouse] Navigate   |   [ENTER / Click] Confirm   |   [ESC] Resume";
                }

                for (int i = 0; i < m_pauseButtons.Length; i++)
                {
                    bool selected = (i == m_selectedPauseButtonIndex);
                    if (m_pauseButtonHighlights[i] != null && m_pauseButtonHighlights[i].activeSelf != selected)
                    {
                        m_pauseButtonHighlights[i].SetActive(selected);
                    }
                    if (m_pauseButtonBgImages[i] != null)
                    {
                        m_pauseButtonBgImages[i].sprite = selected && m_modernButtonHoverSprite != null
                            ? m_modernButtonHoverSprite
                            : (m_modernButtonNormalSprite != null ? m_modernButtonNormalSprite : s_cachedSolidSprite);
                        m_pauseButtonBgImages[i].color = selected ? Color.white : s_modernGoldAccent;
                    }
                    if (m_pauseButtonLabels[i] != null)
                    {
                        m_pauseButtonLabels[i].color = selected ? s_modernGoldAccent : Color.white;
                    }
                }
            }

            if (IsGameOver && m_gameOverPanel != null)
            {
                if (m_gameOverReasonText != null)
                {
                    m_gameOverReasonText.text = m_gameOverReason;
                }

                if (m_gameOverStatsText != null)
                {
                    int mins = Mathf.FloorToInt(m_survivalTime / 60f);
                    int secs = Mathf.FloorToInt(m_survivalTime % 60f);
                    m_gameOverStatsText.text =
                        $"WAVES SURVIVED :  {Mathf.Max(0, m_currentWave - 1)}\n" +
                        $"ENEMIES DESTROYED :  {m_enemiesDestroyed}\n" +
                        $"SURVIVAL TIME :  {mins:00}:{secs:00}";
                }

                if (m_gameOverFooterHintText != null)
                {
                    m_gameOverFooterHintText.text = isGamepad
                        ? "[D-Pad / Stick] Navigate   |   [A] Confirm"
                        : "[W/S or Mouse] Navigate   |   [ENTER / Click] Confirm";
                }

                for (int i = 0; i < m_gameOverButtons.Length; i++)
                {
                    bool selected = (i == m_selectedGameOverButtonIndex);
                    if (m_gameOverButtonHighlights[i] != null && m_gameOverButtonHighlights[i].activeSelf != selected)
                    {
                        m_gameOverButtonHighlights[i].SetActive(selected);
                    }
                    if (m_gameOverButtonBgImages[i] != null)
                    {
                        m_gameOverButtonBgImages[i].sprite = selected && m_modernButtonHoverSprite != null
                            ? m_modernButtonHoverSprite
                            : (m_modernButtonNormalSprite != null ? m_modernButtonNormalSprite : s_cachedSolidSprite);
                        m_gameOverButtonBgImages[i].color = selected ? Color.white : s_modernGoldAccent;
                    }
                    if (m_gameOverButtonLabels[i] != null)
                    {
                        m_gameOverButtonLabels[i].color = selected ? s_modernGoldAccent : Color.white;
                    }
                }
            }
        }
    }
}
