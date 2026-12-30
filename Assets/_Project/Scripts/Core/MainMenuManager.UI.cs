using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using SpaceDorr.UI;

namespace SpaceDorr.Core
{
    /// <summary>
    /// Bagian partial class MainMenuManager untuk membangun canvas utama, panel navigasi kiri,
    /// serta modal Controls, Settings, dan Credits beserta helper sprite proseduralnya.
    /// </summary>
    public partial class MainMenuManager
    {
        // =====================================================================
        // PUBLIC API — KONSTRUKSI UI & MODAL
        // =====================================================================

        /// <summary>Memastikan Canvas, EventSystem, panel navigasi, dan seluruh modal Main Menu tersedia.</summary>
        public void EnsureUI()
        {
            EnsureEventSystem();

            Transform canvasTrans = transform.Find("MainMenu_Canvas");
            GameObject canvasObj = (canvasTrans != null) ? canvasTrans.gameObject : new GameObject("MainMenu_Canvas");
            if (canvasTrans == null) canvasObj.transform.SetParent(transform, false);

            m_mainCanvas = canvasObj.GetComponent<Canvas>();
            if (m_mainCanvas == null) m_mainCanvas = canvasObj.AddComponent<Canvas>();
            m_mainCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            m_mainCanvas.sortingOrder = 100;

            CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
            if (scaler == null) scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            if (canvasObj.GetComponent<GraphicRaycaster>() == null)
            {
                canvasObj.AddComponent<GraphicRaycaster>();
            }

            // Bersihkan objek Main_Menu warisan lama agar tidak tumpang tindih dengan UI baru.
            GameObject legacyMenu = GameObject.Find("Main_Menu");
            if (legacyMenu != null && legacyMenu != gameObject && !legacyMenu.transform.IsChildOf(transform))
            {
                if (Application.isPlaying) Destroy(legacyMenu);
                else DestroyImmediate(legacyMenu);
            }

            BuildLeftNavigationPanel(canvasObj.transform);
            BuildControlsModal(canvasObj.transform);
            BuildSettingsModal(canvasObj.transform);
            BuildCreditsModal(canvasObj.transform);
        }

        /// <summary>Membuka modal panduan kontrol misi.</summary>
        public void OpenControlsModal()
        {
            CloseAllModals();
            if (m_controlsModal != null) m_controlsModal.SetActive(true);
        }

        /// <summary>Membuka modal pengaturan audio dan tampilan dengan menyinkronkan nilai PlayerPrefs.</summary>
        public void OpenSettingsModal()
        {
            CloseAllModals();
            if (m_settingsModal != null)
            {
                m_settingsModal.SetActive(true);
                if (m_musicVolumeSlider != null)
                    m_musicVolumeSlider.value = PlayerPrefs.GetFloat(k_PrefMusicVolume, k_DefaultMusicVolume);
                if (m_sfxVolumeSlider != null)
                    m_sfxVolumeSlider.value = PlayerPrefs.GetFloat(k_PrefSfxVolume, k_DefaultSfxVolume);
                if (m_fullscreenToggle != null)
                    m_fullscreenToggle.isOn = Screen.fullScreen;
            }
        }

        /// <summary>Membuka modal kredit pengembang.</summary>
        public void OpenCreditsModal()
        {
            CloseAllModals();
            if (m_creditsModal != null) m_creditsModal.SetActive(true);
        }

        // =====================================================================
        // PRIVATE HELPERS — PANEL NAVIGASI & EVENT SYSTEM
        // =====================================================================

        private void EnsureEventSystem()
        {
            EventSystem es = FindAnyObjectByType<EventSystem>();
            if (es == null)
            {
                GameObject esObj = new GameObject("EventSystem");
                es = esObj.AddComponent<EventSystem>();
            }

            StandaloneInputModule legacyMod = es.GetComponent<StandaloneInputModule>();
            if (legacyMod != null)
            {
                if (Application.isPlaying) Destroy(legacyMod);
                else DestroyImmediate(legacyMod);
            }

            if (es.GetComponent<InputSystemUIInputModule>() == null)
            {
                es.gameObject.AddComponent<InputSystemUIInputModule>();
            }
        }

        private void BuildLeftNavigationPanel(Transform canvasRoot)
        {
            Transform panelTrans = canvasRoot.Find("LeftMenu_Panel");
            m_menuPanel = (panelTrans != null) ? panelTrans.gameObject : new GameObject("LeftMenu_Panel", typeof(RectTransform), typeof(Image));
            if (panelTrans == null) m_menuPanel.transform.SetParent(canvasRoot, false);

            RectTransform panelRect = m_menuPanel.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0f, 0f);
            panelRect.anchorMax = new Vector2(0f, 1f);
            panelRect.pivot = new Vector2(0f, 0.5f);
            panelRect.anchoredPosition = new Vector2(90f, 0f);
            panelRect.sizeDelta = new Vector2(580f, 0f);

            Image panelBg = m_menuPanel.GetComponent<Image>();
            panelBg.sprite = m_cachedBorderSprite;
            panelBg.type = Image.Type.Sliced;
            panelBg.color = m_darkBgColor;

            GetOrCreateText(
                m_menuPanel.transform,
                "Title_Header",
                "SPACE FIGHTER",
                52,
                FontStyle.Bold,
                TextAnchor.MiddleLeft,
                m_cyanAccent,
                new Vector2(290f, 380f),
                new Vector2(520f, 65f)
            );

            GetOrCreateText(
                m_menuPanel.transform,
                "Title_Sub",
                "GALAXY INFILTRATOR",
                24,
                FontStyle.Bold,
                TextAnchor.MiddleLeft,
                m_goldAccent,
                new Vector2(290f, 328f),
                new Vector2(520f, 36f)
            );

            CreateDivider(m_menuPanel.transform, "Title_Divider", new Vector2(290f, 298f), new Vector2(500f, 4f), m_cyanAccent);

            GetOrCreateText(
                m_menuPanel.transform,
                "Title_StatusTag",
                "DEFENSE PROTOCOL ACTIVE  //  SECTOR 04",
                13,
                FontStyle.Bold,
                TextAnchor.MiddleLeft,
                new Color(0.6f, 0.85f, 1.0f, 0.85f),
                new Vector2(290f, 275f),
                new Vector2(500f, 24f)
            );

            m_mainButtons.Clear();
            m_buttonHighlights.Clear();

            string[] btnLabels = new string[]
            {
                "START MISSION",
                "CONTROLS & GUIDE",
                "SETTINGS",
                "CREDITS",
                "EXIT GAME"
            };

            Color[] btnAccents = new Color[]
            {
                m_goldAccent,
                m_cyanAccent,
                m_cyanAccent,
                m_cyanAccent,
                m_redAccent
            };

            float startY = 195f;
            float spacing = 88f;

            for (int i = 0; i < btnLabels.Length; i++)
            {
                int idx = i;
                Vector2 pos = new Vector2(290f, startY - (i * spacing));
                Vector2 size = new Vector2(490f, 66f);

                CreateMenuButton(
                    m_menuPanel.transform,
                    "Btn_" + i,
                    btnLabels[i],
                    pos,
                    size,
                    btnAccents[i],
                    () => OnMenuButtonClicked(idx),
                    out Button btn,
                    out GameObject highlight,
                    out Text lblText
                );

                if (idx == 0) m_launchButtonText = lblText;

                m_mainButtons.Add(btn);
                m_buttonHighlights.Add(highlight);
            }

            GetOrCreateText(
                m_menuPanel.transform,
                "Footer_Info",
                "PGC // HIKMAL MAULANA (233040091)   |   UNPAS",
                13,
                FontStyle.Bold,
                TextAnchor.MiddleCenter,
                new Color(0.55f, 0.75f, 0.95f, 0.65f),
                new Vector2(290f, -440f),
                new Vector2(520f, 30f)
            );

            GetOrCreateText(
                m_menuPanel.transform,
                "Footer_ControlsHint",
                "[Mouse Click]  |  [W/S/Arrows] Navigate  |  [Space/Enter/Gamepad A] Confirm",
                12,
                FontStyle.Normal,
                TextAnchor.MiddleCenter,
                new Color(0.8f, 0.8f, 0.8f, 0.55f),
                new Vector2(290f, -470f),
                new Vector2(520f, 26f)
            );
        }

        private void CreateMenuButton(
            Transform parent,
            string name,
            string label,
            Vector2 anchoredPos,
            Vector2 size,
            Color accentColor,
            UnityEngine.Events.UnityAction onClickAction,
            out Button btnComp,
            out GameObject highlightObj,
            out Text labelText)
        {
            Transform existing = parent.Find(name);
            GameObject btnObj = (existing != null) ? existing.gameObject : new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            if (existing == null) btnObj.transform.SetParent(parent, false);

            RectTransform rect = btnObj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 0.5f);
            rect.anchorMax = new Vector2(0f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = size;

            Image bgImg = btnObj.GetComponent<Image>();
            bgImg.sprite = m_cachedBorderSprite;
            bgImg.type = Image.Type.Sliced;
            bgImg.color = new Color(accentColor.r * 0.25f, accentColor.g * 0.25f, accentColor.b * 0.25f, 0.90f);

            Transform hlTrans = btnObj.transform.Find("HighlightBorder");
            highlightObj = (hlTrans != null) ? hlTrans.gameObject : new GameObject("HighlightBorder", typeof(RectTransform), typeof(Image));
            if (hlTrans == null) highlightObj.transform.SetParent(btnObj.transform, false);

            RectTransform hlRect = highlightObj.GetComponent<RectTransform>();
            hlRect.anchorMin = Vector2.zero;
            hlRect.anchorMax = Vector2.one;
            hlRect.offsetMin = new Vector2(-3f, -3f);
            hlRect.offsetMax = new Vector2(3f, 3f);

            Image hlImg = highlightObj.GetComponent<Image>();
            hlImg.sprite = m_cachedBorderSprite;
            hlImg.type = Image.Type.Sliced;
            hlImg.color = accentColor;
            hlImg.raycastTarget = false;
            highlightObj.SetActive(false);

            btnComp = btnObj.GetComponent<Button>();
            btnComp.targetGraphic = bgImg;

            ColorBlock cb = btnComp.colors;
            cb.normalColor = bgImg.color;
            cb.highlightedColor = new Color(accentColor.r * 0.45f, accentColor.g * 0.45f, accentColor.b * 0.45f, 1f);
            cb.pressedColor = accentColor;
            cb.selectedColor = cb.highlightedColor;
            cb.fadeDuration = 0.08f;
            btnComp.colors = cb;

            btnComp.onClick.RemoveAllListeners();
            btnComp.onClick.AddListener(onClickAction);

            int bIdx = m_mainButtons.Count;
            EventTrigger trigger = btnObj.GetComponent<EventTrigger>();
            if (trigger == null) trigger = btnObj.AddComponent<EventTrigger>();
            trigger.triggers.Clear();

            EventTrigger.Entry enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            enter.callback.AddListener((_) =>
            {
                SelectButton(bIdx, playSound: true);
            });
            trigger.triggers.Add(enter);

            labelText = GetOrCreateText(
                btnObj.transform,
                "Btn_Label",
                label,
                18,
                FontStyle.Bold,
                TextAnchor.MiddleCenter,
                Color.white,
                Vector2.zero,
                size
            );
        }

        private void OnMenuButtonClicked(int index)
        {
            if (m_isTransitioning) return;
            PlaySfx(m_clickSfxClip, 1.0f);

            switch (index)
            {
                case 0:
                    StartGame();
                    break;
                case 1:
                    OpenControlsModal();
                    break;
                case 2:
                    OpenSettingsModal();
                    break;
                case 3:
                    OpenCreditsModal();
                    break;
                case 4:
                    QuitGame();
                    break;
            }
        }

        // =====================================================================
        // PRIVATE HELPERS — MODAL CONTROLS, SETTINGS & CREDITS
        // =====================================================================

        private bool AnyModalOpen()
        {
            return (m_controlsModal != null && m_controlsModal.activeSelf)
                || (m_settingsModal != null && m_settingsModal.activeSelf)
                || (m_creditsModal != null && m_creditsModal.activeSelf);
        }

        private void CloseAllModals()
        {
            if (m_controlsModal != null) m_controlsModal.SetActive(false);
            if (m_settingsModal != null) m_settingsModal.SetActive(false);
            if (m_creditsModal != null) m_creditsModal.SetActive(false);
        }

        private void BuildControlsModal(Transform canvasRoot)
        {
            m_controlsModal = CreateModalWindow(
                canvasRoot,
                "Controls_Modal",
                "MISSION BRIEFING & CONTROLS",
                new Vector2(980f, 620f),
                m_cyanAccent,
                out GameObject window
            );

            CreateDivider(window.transform, "Div_Col1", new Vector2(-230f, 215f), new Vector2(420f, 3f), m_cyanAccent);
            GetOrCreateText(
                window.transform,
                "Header_Ship",
                "SPACESHIP DOGFIGHT CONTROLS",
                19,
                FontStyle.Bold,
                TextAnchor.MiddleCenter,
                m_cyanAccent,
                new Vector2(-230f, 235f),
                new Vector2(420f, 30f)
            );

            string shipControls =
                "<b>[ W ]</b> Throttle Forward (Accelerate)\n" +
                "<b>[ S ]</b> Reverse Throttle / Airbrake\n" +
                "<b>[ A / D ]</b> Yaw Turn Left / Right\n" +
                "<b>[ Mouse Move ]</b> Pitch Up/Down & Bank Roll\n" +
                "<b>[ Space / Shift ]</b> Vertical Thrusters / Boost\n" +
                "<b>[ Left Click / RT ]</b> Fire Dual Laser Blasters\n" +
                "<b>[ Right Click / LT ]</b> Target Lock-On Aim Assist\n" +
                "<b>[ E ]</b> Disembark to Station (when docked)";

            GetOrCreateText(
                window.transform,
                "Body_Ship",
                shipControls,
                16,
                FontStyle.Normal,
                TextAnchor.UpperLeft,
                Color.white,
                new Vector2(-230f, 30f),
                new Vector2(420f, 340f)
            );

            CreateDivider(window.transform, "Div_Col2", new Vector2(230f, 215f), new Vector2(420f, 3f), m_goldAccent);
            GetOrCreateText(
                window.transform,
                "Header_Station",
                "STATION / CHARACTER CONTROLS",
                19,
                FontStyle.Bold,
                TextAnchor.MiddleCenter,
                m_goldAccent,
                new Vector2(230f, 235f),
                new Vector2(420f, 30f)
            );

            string charControls =
                "<b>[ W / A / S / D ]</b> Walk / Run Movement\n" +
                "<b>[ Mouse ]</b> Third-Person Camera Look\n" +
                "<b>[ Space ]</b> Jump Obstacles\n" +
                "<b>[ Left Click ]</b> Fire Handheld Blaster\n" +
                "<b>[ E ]</b> Board Spaceship Cockpit\n\n" +
                "<b>MISSION OBJECTIVE:</b>\n" +
                "Board the StarSparrow Fighter, defend the Space Station from enemy fighter squadrons, and survive incoming assault waves!";

            GetOrCreateText(
                window.transform,
                "Body_Station",
                charControls,
                16,
                FontStyle.Normal,
                TextAnchor.UpperLeft,
                Color.white,
                new Vector2(230f, 30f),
                new Vector2(420f, 340f)
            );

            CreateCloseButton(window.transform, () => CloseAllModals(), new Vector2(0f, -250f));
            m_controlsModal.SetActive(false);
        }

        private void BuildSettingsModal(Transform canvasRoot)
        {
            m_settingsModal = CreateModalWindow(
                canvasRoot,
                "Settings_Modal",
                "AUDIO & DISPLAY SETTINGS",
                new Vector2(720f, 520f),
                m_goldAccent,
                out GameObject window
            );

            GetOrCreateText(
                window.transform,
                "Label_Music",
                "MUSIC VOLUME",
                18,
                FontStyle.Bold,
                TextAnchor.MiddleLeft,
                Color.white,
                new Vector2(-150f, 130f),
                new Vector2(240f, 30f)
            );

            m_musicVolumeSlider = CreateSlider(window.transform, "Slider_Music", new Vector2(120f, 130f), new Vector2(260f, 24f), (val) =>
            {
                PlayerPrefs.SetFloat(k_PrefMusicVolume, val);
                PlayerPrefs.Save();
                if (m_musicSource != null) m_musicSource.volume = val;
            });

            GetOrCreateText(
                window.transform,
                "Label_SFX",
                "SFX VOLUME",
                18,
                FontStyle.Bold,
                TextAnchor.MiddleLeft,
                Color.white,
                new Vector2(-150f, 50f),
                new Vector2(240f, 30f)
            );

            m_sfxVolumeSlider = CreateSlider(window.transform, "Slider_SFX", new Vector2(120f, 50f), new Vector2(260f, 24f), (val) =>
            {
                PlayerPrefs.SetFloat(k_PrefSfxVolume, val);
                PlayerPrefs.Save();
                if (m_sfxSource != null) m_sfxSource.volume = val;
                PlaySfx(m_hoverSfxClip, 0.5f);
            });

            GetOrCreateText(
                window.transform,
                "Label_Fullscreen",
                "FULLSCREEN DISPLAY",
                18,
                FontStyle.Bold,
                TextAnchor.MiddleLeft,
                Color.white,
                new Vector2(-150f, -30f),
                new Vector2(240f, 30f)
            );

            m_fullscreenToggle = CreateToggle(window.transform, "Toggle_Fullscreen", new Vector2(120f, -30f), (isFull) =>
            {
                Screen.fullScreen = isFull;
            });

            GetOrCreateText(
                window.transform,
                "Label_Quality",
                "GRAPHICS PRESET: HIGH RESOLUTION URP",
                14,
                FontStyle.Normal,
                TextAnchor.MiddleCenter,
                new Color(0.7f, 0.85f, 1.0f, 0.8f),
                new Vector2(0f, -110f),
                new Vector2(500f, 30f)
            );

            CreateCloseButton(window.transform, () => CloseAllModals(), new Vector2(0f, -195f));
            m_settingsModal.SetActive(false);
        }

        private void BuildCreditsModal(Transform canvasRoot)
        {
            m_creditsModal = CreateModalWindow(
                canvasRoot,
                "Credits_Modal",
                "DEVELOPER CREDITS",
                new Vector2(720f, 480f),
                m_cyanAccent,
                out GameObject window
            );

            string creditsContent =
                "<b>PRAKTIKUM PEMROGRAMAN GAME (PGC)</b>\n\n" +
                "<color=#FFAA1D>PROJECT:</color> Space Fighter Dogfight & Combat System\n\n" +
                "<color=#4DEEEA>DEVELOPED BY:</color>\n" +
                "<b>Hikmal Maulana</b>\n" +
                "NIM: <b>233040091</b>\n\n" +
                "Program Studi Teknik Informatika\n" +
                "Fakultas Teknik - Universitas Pasundan (UNPAS)\n" +
                "Bandung, Indonesia";

            GetOrCreateText(
                window.transform,
                "Body_Credits",
                creditsContent,
                18,
                FontStyle.Normal,
                TextAnchor.MiddleCenter,
                Color.white,
                new Vector2(0f, 25f),
                new Vector2(620f, 280f)
            );

            CreateCloseButton(window.transform, () => CloseAllModals(), new Vector2(0f, -175f));
            m_creditsModal.SetActive(false);
        }

        // =====================================================================
        // PRIVATE HELPERS — KOMPONEN UI & RESOURCE PROSEDURAL
        // =====================================================================

        private GameObject CreateModalWindow(
            Transform parent,
            string name,
            string title,
            Vector2 size,
            Color headerAccent,
            out GameObject windowObj)
        {
            Transform existing = parent.Find(name);
            GameObject modalObj = (existing != null) ? existing.gameObject : new GameObject(name, typeof(RectTransform), typeof(Image));
            if (existing == null) modalObj.transform.SetParent(parent, false);

            RectTransform mRect = modalObj.GetComponent<RectTransform>();
            mRect.anchorMin = Vector2.zero;
            mRect.anchorMax = Vector2.one;
            mRect.offsetMin = Vector2.zero;
            mRect.offsetMax = Vector2.zero;

            Image mBg = modalObj.GetComponent<Image>();
            mBg.sprite = m_cachedSolidSprite;
            mBg.color = new Color(0.02f, 0.04f, 0.07f, 0.88f);

            Transform wTrans = modalObj.transform.Find("WindowFrame");
            windowObj = (wTrans != null) ? wTrans.gameObject : new GameObject("WindowFrame", typeof(RectTransform), typeof(Image));
            if (wTrans == null) windowObj.transform.SetParent(modalObj.transform, false);

            RectTransform wRect = windowObj.GetComponent<RectTransform>();
            wRect.anchorMin = new Vector2(0.5f, 0.5f);
            wRect.anchorMax = new Vector2(0.5f, 0.5f);
            wRect.pivot = new Vector2(0.5f, 0.5f);
            wRect.anchoredPosition = Vector2.zero;
            wRect.sizeDelta = size;

            Image wBg = windowObj.GetComponent<Image>();
            wBg.sprite = m_cachedBorderSprite;
            wBg.type = Image.Type.Sliced;
            wBg.color = m_darkBgColor;

            GetOrCreateText(
                windowObj.transform,
                "Title",
                title,
                24,
                FontStyle.Bold,
                TextAnchor.MiddleCenter,
                headerAccent,
                new Vector2(0f, (size.y * 0.5f) - 40f),
                new Vector2(size.x - 60f, 40f)
            );

            CreateDivider(
                windowObj.transform,
                "Title_Div",
                new Vector2(0f, (size.y * 0.5f) - 65f),
                new Vector2(size.x - 100f, 3f),
                headerAccent
            );

            return modalObj;
        }

        private void CreateCloseButton(Transform parent, UnityEngine.Events.UnityAction onClose, Vector2 anchoredPos)
        {
            CreateMenuButton(
                parent,
                "Btn_Close",
                "BACK TO MENU",
                anchoredPos,
                new Vector2(280f, 54f),
                m_goldAccent,
                onClose,
                out _,
                out _,
                out _
            );
        }

        private Slider CreateSlider(Transform parent, string name, Vector2 anchoredPos, Vector2 size, UnityEngine.Events.UnityAction<float> onValueChanged)
        {
            Transform existing = parent.Find(name);
            GameObject sObj = (existing != null) ? existing.gameObject : new GameObject(name, typeof(RectTransform), typeof(Slider));
            if (existing == null) sObj.transform.SetParent(parent, false);

            RectTransform sRect = sObj.GetComponent<RectTransform>();
            sRect.anchorMin = new Vector2(0.5f, 0.5f);
            sRect.anchorMax = new Vector2(0.5f, 0.5f);
            sRect.pivot = new Vector2(0.5f, 0.5f);
            sRect.anchoredPosition = anchoredPos;
            sRect.sizeDelta = size;

            Slider slider = sObj.GetComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;

            Transform bgTrans = sObj.transform.Find("Background");
            GameObject bgObj = (bgTrans != null) ? bgTrans.gameObject : new GameObject("Background", typeof(RectTransform), typeof(Image));
            if (bgTrans == null) bgObj.transform.SetParent(sObj.transform, false);

            RectTransform bgRect = bgObj.GetComponent<RectTransform>();
            bgRect.anchorMin = Vector2.zero;
            bgRect.anchorMax = Vector2.one;
            bgRect.offsetMin = Vector2.zero;
            bgRect.offsetMax = Vector2.zero;

            Image bgImg = bgObj.GetComponent<Image>();
            bgImg.sprite = m_cachedSolidSprite;
            bgImg.color = new Color(0.12f, 0.16f, 0.24f, 1f);

            Transform fillAreaTrans = sObj.transform.Find("Fill Area");
            GameObject fillAreaObj = (fillAreaTrans != null) ? fillAreaTrans.gameObject : new GameObject("Fill Area", typeof(RectTransform));
            if (fillAreaTrans == null) fillAreaObj.transform.SetParent(sObj.transform, false);

            RectTransform faRect = fillAreaObj.GetComponent<RectTransform>();
            faRect.anchorMin = Vector2.zero;
            faRect.anchorMax = Vector2.one;
            faRect.offsetMin = new Vector2(2f, 2f);
            faRect.offsetMax = new Vector2(-2f, -2f);

            Transform fillTrans = fillAreaObj.transform.Find("Fill");
            GameObject fillObj = (fillTrans != null) ? fillTrans.gameObject : new GameObject("Fill", typeof(RectTransform), typeof(Image));
            if (fillTrans == null) fillObj.transform.SetParent(fillAreaObj.transform, false);

            Image fillImg = fillObj.GetComponent<Image>();
            fillImg.sprite = m_cachedSolidSprite;
            fillImg.color = m_goldAccent;

            slider.targetGraphic = bgImg;
            slider.fillRect = fillObj.GetComponent<RectTransform>();

            slider.onValueChanged.RemoveAllListeners();
            slider.onValueChanged.AddListener(onValueChanged);

            return slider;
        }

        private Toggle CreateToggle(Transform parent, string name, Vector2 anchoredPos, UnityEngine.Events.UnityAction<bool> onToggleChanged)
        {
            Transform existing = parent.Find(name);
            GameObject tObj = (existing != null) ? existing.gameObject : new GameObject(name, typeof(RectTransform), typeof(Toggle));
            if (existing == null) tObj.transform.SetParent(parent, false);

            RectTransform tRect = tObj.GetComponent<RectTransform>();
            tRect.anchorMin = new Vector2(0.5f, 0.5f);
            tRect.anchorMax = new Vector2(0.5f, 0.5f);
            tRect.pivot = new Vector2(0.5f, 0.5f);
            tRect.anchoredPosition = anchoredPos;
            tRect.sizeDelta = new Vector2(36f, 36f);

            Toggle toggle = tObj.GetComponent<Toggle>();

            Transform bgTrans = tObj.transform.Find("Background");
            GameObject bgObj = (bgTrans != null) ? bgTrans.gameObject : new GameObject("Background", typeof(RectTransform), typeof(Image));
            if (bgTrans == null) bgObj.transform.SetParent(tObj.transform, false);

            RectTransform bgRect = bgObj.GetComponent<RectTransform>();
            bgRect.anchorMin = Vector2.zero;
            bgRect.anchorMax = Vector2.one;
            bgRect.offsetMin = Vector2.zero;
            bgRect.offsetMax = Vector2.zero;

            Image bgImg = bgObj.GetComponent<Image>();
            bgImg.sprite = m_cachedBorderSprite;
            bgImg.type = Image.Type.Sliced;
            bgImg.color = new Color(0.12f, 0.18f, 0.28f, 1f);

            Transform checkTrans = bgObj.transform.Find("Checkmark");
            GameObject checkObj = (checkTrans != null) ? checkTrans.gameObject : new GameObject("Checkmark", typeof(RectTransform), typeof(Image));
            if (checkTrans == null) checkObj.transform.SetParent(bgObj.transform, false);

            RectTransform checkRect = checkObj.GetComponent<RectTransform>();
            checkRect.anchorMin = new Vector2(0.2f, 0.2f);
            checkRect.anchorMax = new Vector2(0.8f, 0.8f);
            checkRect.offsetMin = Vector2.zero;
            checkRect.offsetMax = Vector2.zero;

            Image checkImg = checkObj.GetComponent<Image>();
            checkImg.sprite = m_cachedSolidSprite;
            checkImg.color = m_goldAccent;

            toggle.targetGraphic = bgImg;
            toggle.graphic = checkImg;
            toggle.onValueChanged.RemoveAllListeners();
            toggle.onValueChanged.AddListener(onToggleChanged);

            return toggle;
        }

        private void EnsureResources()
        {
            if (m_defaultFont == null)
            {
                m_defaultFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                if (m_defaultFont == null) m_defaultFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
            }

            if (m_cachedSolidSprite == null)
            {
                Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
                for (int y = 0; y < 4; y++)
                    for (int x = 0; x < 4; x++)
                        tex.SetPixel(x, y, Color.white);
                tex.Apply();
                m_cachedSolidSprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 100f);
            }

            if (m_cachedBorderSprite == null)
            {
                int s = 32;
                Texture2D bTex = new Texture2D(s, s, TextureFormat.RGBA32, false);
                bTex.wrapMode = TextureWrapMode.Clamp;
                for (int y = 0; y < s; y++)
                {
                    for (int x = 0; x < s; x++)
                    {
                        bool isBorder = (x < 3 || x >= s - 3 || y < 3 || y >= s - 3);
                        bTex.SetPixel(x, y, isBorder ? Color.white : new Color(1f, 1f, 1f, 0.35f));
                    }
                }
                bTex.Apply();
                m_cachedBorderSprite = Sprite.Create(bTex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(6, 6, 6, 6));
            }
        }

        private Text GetOrCreateText(
            Transform parent,
            string name,
            string content,
            int fontSize,
            FontStyle fontStyle,
            TextAnchor alignment,
            Color color,
            Vector2 anchoredPos,
            Vector2 size)
        {
            Transform existing = parent.Find(name);
            GameObject tObj = (existing != null) ? existing.gameObject : new GameObject(name, typeof(RectTransform), typeof(Text));
            if (existing == null) tObj.transform.SetParent(parent, false);

            RectTransform rect = tObj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 0.5f);
            rect.anchorMax = new Vector2(0f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = size;

            Text txt = tObj.GetComponent<Text>();
            if (m_defaultFont != null) txt.font = m_defaultFont;
            txt.fontSize = fontSize;
            txt.fontStyle = fontStyle;
            txt.alignment = alignment;
            txt.color = color;
            txt.text = content;
            txt.raycastTarget = false;

            return txt;
        }

        private void CreateDivider(Transform parent, string name, Vector2 anchoredPos, Vector2 size, Color color)
        {
            Transform existing = parent.Find(name);
            GameObject divObj = (existing != null) ? existing.gameObject : new GameObject(name, typeof(RectTransform), typeof(Image));
            if (existing == null) divObj.transform.SetParent(parent, false);

            RectTransform rect = divObj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 0.5f);
            rect.anchorMax = new Vector2(0f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = size;

            Image img = divObj.GetComponent<Image>();
            img.sprite = m_cachedSolidSprite;
            img.color = color;
            img.raycastTarget = false;
        }
    }
}
