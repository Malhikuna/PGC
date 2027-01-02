using System;
using System.Collections.Generic;
using SpaceDorr.Building;
using SpaceDorr.Core;
using SpaceDorr.Mining;
using SpaceDorr.Power;
using SpaceDorr.Progression;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SpaceDorr.UI
{
    public partial class ManagementConsoleUI
    {
        // Tab 0: BASE (Overview)
        private TextMeshProUGUI m_ovStorageBig;
        private Image[] m_ovStorageSegs;
        private Image m_ovStorageIcon;

        private TextMeshProUGUI m_ovPowerBig;
        private Image[] m_ovPowerSegs;
        private Image m_ovPowerIcon;

        private TextMeshProUGUI m_ovRateBig;
        private Image m_ovFleetDot;
        private TextMeshProUGUI m_ovFleetTotalText;
        private TextMeshProUGUI m_ovFleetActiveText;
        private TextMeshProUGUI m_ovFleetPausedText;

        private Image m_ovAlertPillBg;
        private Image m_ovAlertIcon;
        private TextMeshProUGUI m_ovAlertText;
        private readonly List<Button> m_overviewButtons = new List<Button>();

        // Tab 1: TRADE (Market)
        private TextMeshProUGUI m_mktSellableBig;
        private TextMeshProUGUI m_mktUnitPriceText;
        private RectTransform m_mktReserveFill;
        private TextMeshProUGUI m_mktReservedText;
        private TextMeshProUGUI m_mktSell10Payout;
        private TextMeshProUGUI m_mktSell50Payout;
        private TextMeshProUGUI m_mktSellAllPayout;
        private Button m_mktSell10Btn;
        private Button m_mktSell50Btn;
        private Button m_mktSellAllBtn;
        private Image m_mktToastIcon;
        private TextMeshProUGUI m_mktToastText;
        private readonly List<Button> m_marketButtons = new List<Button>();

        // Tab 2: RIGS (Facilities)
        private RectTransform m_facilityListRoot;
        private readonly List<FacilityRowWidgets> m_facilityRows = new List<FacilityRowWidgets>();
        private readonly List<Button> m_facilityButtons = new List<Button>();

        // Tab 3: ZONES (Expansion & Automated Excavation)
        private RectTransform m_zoneListRoot;
        private readonly List<ZoneRowWidgets> m_zoneRows = new List<ZoneRowWidgets>();
        private readonly List<Button> m_zoneButtons = new List<Button>();

        // Tab 4: TECH (Upgrades 2x2)
        private readonly UpgradeTileWidgets[] m_upgradeTiles = new UpgradeTileWidgets[4];
        private readonly List<Button> m_upgradeButtons = new List<Button>();

        // Modal Konfirmasi Transaksi Umum (Upgrade / Convert / Excavate / Demolish)
        private GameObject m_confirmModalObj;
        private Image m_confirmModalIcon;
        private TextMeshProUGUI m_confirmModalTitle;
        private TextMeshProUGUI m_confirmModalDetail;
        private Button m_confirmYesBtn;
        private Image m_confirmYesBg;
        private Button m_confirmNoBtn;
        private Action m_pendingConfirmAction;
        private bool IsConfirmModalOpen => m_confirmModalObj != null && m_confirmModalObj.activeSelf;

        private sealed class FacilityRowWidgets
        {
            public GameObject root;
            public MiningFacility facility;
            public PlacedFacility placed;
            public Image badgeBg;
            public TextMeshProUGUI titleText;
            public Image statusPillBg;
            public TextMeshProUGUI statusText;
            public TextMeshProUGUI rateText;
            public TextMeshProUGUI powerText;
            public TextMeshProUGUI levelText;
            public Button priorityBtn;
            public Image priorityIcon;
            public Button upgradeBtn;
            public TextMeshProUGUI upgradeBtnText;
            public Button convertBtn;
            public TextMeshProUGUI convertBtnText;
            public Button demolishBtn;
        }

        private sealed class ZoneRowWidgets
        {
            public GameObject root;
            public BuildZoneGrid zone;
            public Image badgeBg;
            public Image statusPillBg;
            public TextMeshProUGUI statusText;
            public TextMeshProUGUI titleText;
            public TextMeshProUGUI slotText;
            public TextMeshProUGUI powerText;
            public Image[] progressSegs;
            public GameObject progressBarRoot;
            public Button actionBtn;
            public TextMeshProUGUI actionBtnText;
            public Image actionBtnBg;
        }

        private sealed class UpgradeTileWidgets
        {
            public TextMeshProUGUI levelText;
            public Image[] pips;
            public TextMeshProUGUI deltaText;
            public Button installBtn;
            public TextMeshProUGUI installBtnText;
        }

        // =====================================================================
        // TAB 0: BASE (3 Open Vertical Gauge Columns + Bottom Action Strip)
        // =====================================================================
        private GameObject BuildOverviewTab(Transform parent)
        {
            GameObject page = CreateRect(parent, "Tab_Base", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            m_overviewButtons.Clear();

            // 3 spacious open columns separated only by subtle 1px vertical hairlines
            BuildGaugeColumn(page.transform, "ColStorage", 0.0f, 0.333f, "icon_silo", RetroTerminalVisuals.CreamInk, out m_ovStorageIcon, out m_ovStorageBig, out m_ovStorageSegs);
            CreatePanel(page.transform, "Div1", new Vector2(0.333f, 0.34f), new Vector2(0.333f, 0.96f), new Vector2(-1f, 0f), new Vector2(1f, 0f), RetroTerminalVisuals.DividerLine).raycastTarget = false;

            BuildGaugeColumn(page.transform, "ColPower", 0.333f, 0.666f, "icon_power", RetroTerminalVisuals.Teal, out m_ovPowerIcon, out m_ovPowerBig, out m_ovPowerSegs);
            CreatePanel(page.transform, "Div2", new Vector2(0.666f, 0.34f), new Vector2(0.666f, 0.96f), new Vector2(-1f, 0f), new Vector2(1f, 0f), RetroTerminalVisuals.DividerLine).raycastTarget = false;

            // Col 3: Output + compact fleet icon counts
            GameObject col3 = CreateRect(page.transform, "ColOutput", new Vector2(0.666f, 0.30f), new Vector2(1f, 1f), new Vector2(20f, 0f), Vector2.zero);
            CreateIcon(col3.transform, "Icon", "icon_rate", new Vector2(0.5f, 0.80f), new Vector2(72f, 72f), RetroTerminalVisuals.MintGreen);
            m_ovRateBig = CreateText(col3.transform, "Value", "0.0/s", 50f, FontStyles.Bold, RetroTerminalVisuals.MintGreen,
                new Vector2(0f, 0.48f), new Vector2(1f, 0.68f), Vector2.zero, Vector2.zero, TextAlignmentOptions.Center);

            // 3 compact icon+number fleet chips
            GameObject chipRow = CreateRect(col3.transform, "FleetChips", new Vector2(0.06f, 0.14f), new Vector2(0.94f, 0.36f), Vector2.zero, Vector2.zero);
            CreateFleetChip(chipRow.transform, "Total", "icon_drill", 0.17f, RetroTerminalVisuals.CreamInk, out _, out m_ovFleetTotalText);
            CreateFleetChip(chipRow.transform, "Active", "icon_rate", 0.50f, RetroTerminalVisuals.MintGreen, out m_ovFleetDot, out m_ovFleetActiveText);
            CreateFleetChip(chipRow.transform, "Alert", "icon_alert", 0.83f, RetroTerminalVisuals.Amber, out _, out m_ovFleetPausedText);

            // Single horizontal rule dividing top gauges from bottom action strip
            CreatePanel(page.transform, "BottomRule", new Vector2(0f, 0.25f), new Vector2(1f, 0.25f), Vector2.zero, new Vector2(0f, 2f), RetroTerminalVisuals.DividerLine).raycastTarget = false;

            // Left: Dynamic status pill (icon + 1-2 words)
            m_ovAlertPillBg = CreateRoundedPanel(page.transform, "AlertPill",
                new Vector2(0f, 0.04f), new Vector2(0.32f, 0.19f), Vector2.zero, Vector2.zero, RetroTerminalVisuals.TileSurface);
            m_ovAlertIcon = CreateIcon(m_ovAlertPillBg.transform, "Icon", "icon_overview", new Vector2(0f, 0.5f), new Vector2(44f, 44f), RetroTerminalVisuals.MintGreen);
            m_ovAlertIcon.rectTransform.anchoredPosition = new Vector2(42f, 0f);
            m_ovAlertText = CreateText(m_ovAlertPillBg.transform, "Text", "NOMINAL", 26f, FontStyles.Bold, RetroTerminalVisuals.MintGreen,
                new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(78f, 0f), new Vector2(-16f, 0f), TextAlignmentOptions.Left);

            // Right: 3 chunky icon-first quick buttons
            AddOverviewJumpBtn(page.transform, "icon_market", "SELL", 0.36f, 0.56f, 1, RetroTerminalVisuals.Amber, RetroTerminalVisuals.DarkInk);
            AddOverviewJumpBtn(page.transform, "icon_drill", "RIGS", 0.58f, 0.78f, 2, RetroTerminalVisuals.TileSurfaceHover, RetroTerminalVisuals.CreamInk);
            AddOverviewJumpBtn(page.transform, "icon_upgrade", "TECH", 0.80f, 1.00f, 4, RetroTerminalVisuals.TileSurfaceHover, RetroTerminalVisuals.Teal);

            return page;
        }

        private static void BuildGaugeColumn(Transform parent, string name, float xMin, float xMax, string iconName, Color accent,
            out Image iconRef, out TextMeshProUGUI valueRef, out Image[] segsRef)
        {
            GameObject col = CreateRect(parent, name, new Vector2(xMin, 0.30f), new Vector2(xMax, 1f), new Vector2(20f, 0f), new Vector2(-20f, 0f));
            iconRef = CreateIcon(col.transform, "Icon", iconName, new Vector2(0.5f, 0.80f), new Vector2(72f, 72f), accent);
            valueRef = CreateText(col.transform, "Value", "0/0", 48f, FontStyles.Bold, accent,
                new Vector2(0f, 0.48f), new Vector2(1f, 0.68f), Vector2.zero, Vector2.zero, TextAlignmentOptions.Center);
            segsRef = CreateSegmentedBar(col.transform, "Bar", 10, 8f,
                new Vector2(0.06f, 0.19f), new Vector2(0.94f, 0.32f), Vector2.zero, Vector2.zero);
        }

        private static void CreateFleetChip(Transform parent, string name, string iconName, float anchorX, Color color, out Image iconRef, out TextMeshProUGUI countText)
        {
            GameObject chip = CreateRect(parent, name, new Vector2(anchorX, 0.5f), new Vector2(anchorX, 0.5f), new Vector2(-46f, -38f), new Vector2(46f, 38f));
            iconRef = CreateIcon(chip.transform, "Icon", iconName, new Vector2(0.5f, 0.72f), new Vector2(36f, 36f), color);
            countText = CreateText(chip.transform, "Count", "0", 30f, FontStyles.Bold, color,
                new Vector2(0f, 0f), new Vector2(1f, 0.48f), Vector2.zero, Vector2.zero, TextAlignmentOptions.Center);
        }

        private void AddOverviewJumpBtn(Transform parent, string iconName, string label, float xMin, float xMax, int targetTab, Color bgCol, Color fgCol)
        {
            Button btn = CreateIconTextButton(parent, $"Jump_{label}", iconName, label,
                new Vector2(xMin, 0.04f), new Vector2(xMax, 0.19f), bgCol, fgCol, 24f, 40f);
            btn.onClick.AddListener(() => SelectTab(targetTab, playAudio: true));
            m_overviewButtons.Add(btn);
        }

        // =====================================================================
        // TAB 1: TRADE (Big Ore Counter + Lock Stepper + 3 Solid Sell Actions)
        // =====================================================================
        private GameObject BuildMarketTab(Transform parent)
        {
            GameObject page = CreateRect(parent, "Tab_Trade", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            m_marketButtons.Clear();

            // Left open zone
            GameObject left = CreateRect(page.transform, "TradeLeft", new Vector2(0f, 0f), new Vector2(0.54f, 1f), Vector2.zero, new Vector2(-28f, 0f));

            CreateIcon(left.transform, "OreIcon", "icon_ore", new Vector2(0.14f, 0.78f), new Vector2(92f, 92f), RetroTerminalVisuals.CreamInk);
            m_mktSellableBig = CreateText(left.transform, "SellableBig", "0", 88f, FontStyles.Bold, RetroTerminalVisuals.CreamInk,
                new Vector2(0.30f, 0.62f), new Vector2(0.76f, 0.94f), Vector2.zero, Vector2.zero, TextAlignmentOptions.Left);

            // Unit price badge
            Image priceBadge = CreateRoundedPanel(left.transform, "PriceBadge",
                new Vector2(0.74f, 0.70f), new Vector2(1f, 0.86f), Vector2.zero, Vector2.zero, RetroTerminalVisuals.TileSurface);
            CreateIcon(priceBadge.transform, "Coin", "icon_credits", new Vector2(0f, 0.5f), new Vector2(30f, 30f), RetroTerminalVisuals.Amber)
                .rectTransform.anchoredPosition = new Vector2(28f, 0f);
            m_mktUnitPriceText = CreateText(priceBadge.transform, "Price", "10", 28f, FontStyles.Bold, RetroTerminalVisuals.Amber,
                new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(52f, 0f), new Vector2(-10f, 0f), TextAlignmentOptions.Center);

            // Dual-color Reserve vs Sellable bar
            Image track = CreateRoundedPanel(left.transform, "ReserveTrack",
                new Vector2(0f, 0.44f), new Vector2(1f, 0.52f), Vector2.zero, Vector2.zero, RetroTerminalVisuals.TealDim);
            GameObject fillObj = CreateRect(track.transform, "ReserveFill", Vector2.zero, new Vector2(0f, 1f), new Vector2(4f, 4f), new Vector2(-4f, -4f));
            m_mktReserveFill = fillObj.GetComponent<RectTransform>();
            Image fillImg = fillObj.AddComponent<Image>();
            fillImg.sprite = RetroTerminalVisuals.RoundedBadgeSprite;
            fillImg.type = Image.Type.Sliced;
            fillImg.color = RetroTerminalVisuals.Amber;
            fillImg.raycastTarget = false;

            // Lock icon + reserved number
            CreateIcon(left.transform, "LockIcon", "icon_lock", new Vector2(0.06f, 0.30f), new Vector2(40f, 40f), RetroTerminalVisuals.Amber);
            m_mktReservedText = CreateText(left.transform, "ReservedNum", "0", 40f, FontStyles.Bold, RetroTerminalVisuals.Amber,
                new Vector2(0.13f, 0.22f), new Vector2(0.55f, 0.38f), Vector2.zero, Vector2.zero, TextAlignmentOptions.Left);

            // 4 clean stepper buttons
            int[] deltas = { -50, -10, 10, 50 };
            string[] labels = { "-50", "-10", "+10", "+50" };
            for (int i = 0; i < 4; i++)
            {
                int capturedDelta = deltas[i];
                float x0 = i * 0.255f;
                float x1 = x0 + 0.230f;
                Button btn = CreateTextRoundedButton(left.transform, $"Step_{labels[i]}", labels[i],
                    new Vector2(x0, 0.04f), new Vector2(x1, 0.18f), RetroTerminalVisuals.TileSurfaceHover, RetroTerminalVisuals.CreamInk, 26f);
                btn.onClick.AddListener(() => AdjustReserved(capturedDelta));
                m_marketButtons.Add(btn);
            }

            // Vertical divider
            CreatePanel(page.transform, "TradeDiv", new Vector2(0.54f, 0.04f), new Vector2(0.54f, 0.96f), new Vector2(-1f, 0f), new Vector2(1f, 0f), RetroTerminalVisuals.DividerLine).raycastTarget = false;

            // Right open zone: 3 chunky Sell buttons + compact payout toast
            GameObject right = CreateRect(page.transform, "TradeRight", new Vector2(0.54f, 0f), new Vector2(1f, 1f), new Vector2(28f, 0f), Vector2.zero);

            m_mktSell10Btn = CreateSellRowButton(right.transform, "Sell10", "10", 0.72f, 0.92f, RetroTerminalVisuals.TileSurfaceHover, RetroTerminalVisuals.CreamInk, () => SellMinerals(10), out m_mktSell10Payout);
            m_mktSell50Btn = CreateSellRowButton(right.transform, "Sell50", "50", 0.48f, 0.68f, RetroTerminalVisuals.TileSurfaceHover, RetroTerminalVisuals.Teal, () => SellMinerals(50), out m_mktSell50Payout);
            m_mktSellAllBtn = CreateSellRowButton(right.transform, "SellAll", "ALL", 0.24f, 0.44f, RetroTerminalVisuals.Amber, RetroTerminalVisuals.DarkInk, () =>
            {
                int amt = CentralStorage.Instance != null ? CentralStorage.Instance.SellableAmount : 0;
                SellMinerals(amt);
            }, out m_mktSellAllPayout);

            m_marketButtons.Add(m_mktSell10Btn);
            m_marketButtons.Add(m_mktSell50Btn);
            m_marketButtons.Add(m_mktSellAllBtn);

            // Compact transaction toast
            m_mktToastIcon = CreateIcon(right.transform, "ToastIcon", "icon_credits", new Vector2(0.08f, 0.10f), new Vector2(36f, 36f), RetroTerminalVisuals.MintGreen);
            m_mktToastText = CreateText(right.transform, "ToastText", "READY", 28f, FontStyles.Bold, RetroTerminalVisuals.MintGreen,
                new Vector2(0.16f, 0.03f), new Vector2(1f, 0.17f), Vector2.zero, Vector2.zero, TextAlignmentOptions.Left);

            return page;
        }

        private static Button CreateSellRowButton(Transform parent, string name, string amountLabel, float yMin, float yMax, Color bgCol, Color fgCol, UnityEngine.Events.UnityAction onClick, out TextMeshProUGUI payoutText)
        {
            GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            obj.transform.SetParent(parent, false);
            RectTransform rt = obj.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, yMin);
            rt.anchorMax = new Vector2(1f, yMax);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            Image bg = obj.GetComponent<Image>();
            bg.sprite = RetroTerminalVisuals.RoundedBadgeSprite;
            bg.type = Image.Type.Sliced;
            bg.color = bgCol;

            Button btn = obj.GetComponent<Button>();
            btn.targetGraphic = bg;
            Navigation nav = btn.navigation;
            nav.mode = Navigation.Mode.None;
            btn.navigation = nav;
            btn.onClick.AddListener(onClick);

            CreateIcon(obj.transform, "Icon", "icon_market", new Vector2(0f, 0.5f), new Vector2(46f, 46f), fgCol)
                .rectTransform.anchoredPosition = new Vector2(48f, 0f);
            CreateText(obj.transform, "Qty", amountLabel, 40f, FontStyles.Bold, fgCol,
                new Vector2(0f, 0f), new Vector2(0.46f, 1f), new Vector2(88f, 0f), Vector2.zero, TextAlignmentOptions.Left);

            payoutText = CreateText(obj.transform, "Payout", "+0", 34f, FontStyles.Bold, fgCol,
                new Vector2(0.46f, 0f), new Vector2(1f, 1f), Vector2.zero, new Vector2(-34f, 0f), TextAlignmentOptions.Right);
            return btn;
        }

        // =====================================================================
        // TAB 2: RIGS (Clean Open Rows with Colored Drill Badges & Bar Icons)
        // =====================================================================
        private GameObject BuildFacilitiesTab(Transform parent)
        {
            GameObject page = CreateRect(parent, "Tab_Rigs", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            GameObject scrollObj = CreateRect(page.transform, "RigScroll", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            ScrollRect scroll = scrollObj.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.scrollSensitivity = 36f;

            GameObject viewport = CreateRect(scrollObj.transform, "Viewport", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            viewport.AddComponent<Image>().color = Color.clear;
            viewport.AddComponent<RectMask2D>();
            scroll.viewport = viewport.GetComponent<RectTransform>();

            GameObject content = CreateRect(viewport.transform, "Content", new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            m_facilityListRoot = content.GetComponent<RectTransform>();
            m_facilityListRoot.pivot = new Vector2(0.5f, 1f);

            VerticalLayoutGroup layout = content.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 12f;
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            ContentSizeFitter fitter = content.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scroll.content = m_facilityListRoot;
            return page;
        }

        private void RebuildFacilityRows()
        {
            if (m_facilityListRoot == null) return;

            if (m_focusRingObj != null && m_canvasObj != null)
            {
                m_focusRingObj.transform.SetParent(m_canvasObj.transform, false);
                m_focusRingObj.SetActive(false);
            }

            for (int i = 0; i < m_facilityRows.Count; i++)
            {
                if (m_facilityRows[i].root != null) Destroy(m_facilityRows[i].root);
            }
            m_facilityRows.Clear();
            m_facilityButtons.Clear();

            if (MiningManager.Instance == null) return;
            IReadOnlyList<MiningFacility> facilities = MiningManager.Instance.Facilities;

            for (int i = 0; i < facilities.Count; i++)
            {
                MiningFacility fac = facilities[i];
                if (fac == null) continue;

                GameObject row = new GameObject($"Rig_{fac.InstanceId}", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
                row.transform.SetParent(m_facilityListRoot, false);
                row.GetComponent<LayoutElement>().preferredHeight = 140f;
                Image rowBg = row.GetComponent<Image>();
                rowBg.color = Color.clear;

                // Subtle bottom hairline rule (no boxed cards!)
                CreatePanel(row.transform, "Rule", new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, 2f), RetroTerminalVisuals.DividerLine).raycastTarget = false;

                FacilityRowWidgets w = new FacilityRowWidgets { root = row, facility = fac, placed = fac.GetComponent<PlacedFacility>() };

                // Visual tier badge (Coral-Orange for heavy/large drill, Amber for standard — zero "(1x1)"/"(2x2)" text!)
                bool isHeavy = fac.PowerDraw >= 30 || (fac.Definition != null && fac.Definition.FootprintSize.x > 1);
                w.badgeBg = CreateRoundedPanel(row.transform, "Badge",
                    new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(4f, -40f), new Vector2(82f, 40f),
                    isHeavy ? RetroTerminalVisuals.Coral : RetroTerminalVisuals.Amber);
                CreateIcon(w.badgeBg.transform, "DrillIcon", "icon_drill", new Vector2(0.5f, 0.5f), new Vector2(48f, 48f), RetroTerminalVisuals.DarkInk);

                // Clean stripped name (e.g. DRILL-01, DRILL-02, DRILL-03)
                w.titleText = CreateText(row.transform, "Title", StripSizeTag(fac.DisplayLabel), 28f, FontStyles.Bold, RetroTerminalVisuals.CreamInk,
                    new Vector2(0f, 0.52f), new Vector2(0.28f, 0.90f), new Vector2(102f, 0f), Vector2.zero, TextAlignmentOptions.Left);

                // Compact status pill
                w.statusPillBg = CreateRoundedPanel(row.transform, "StatusPill",
                    new Vector2(0f, 0.18f), new Vector2(0f, 0.18f), new Vector2(102f, -18f), new Vector2(204f, 18f), RetroTerminalVisuals.MintGreen);
                w.statusText = CreateText(w.statusPillBg.transform, "Text", "ON", 17f, FontStyles.Bold, RetroTerminalVisuals.DarkInk,
                    Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, TextAlignmentOptions.Center);

                // 3 Icon + Number inline stats
                CreateInlineStat(row.transform, "Rate", "icon_rate", 0.280f, RetroTerminalVisuals.MintGreen, out w.rateText);
                CreateInlineStat(row.transform, "Power", "icon_power", 0.385f, RetroTerminalVisuals.Teal, out w.powerText);
                CreateInlineStat(row.transform, "Level", "icon_upgrade", 0.485f, RetroTerminalVisuals.Amber, out w.levelText);

                MiningFacility captured = fac;
                PlacedFacility capturedPlaced = w.placed;

                // Compact 3-bar Priority icon button
                w.priorityBtn = CreateIconSquareButton(row.transform, "PriorityBtn", "icon_prio_low",
                    new Vector2(1f, 0.5f), new Vector2(-418f, 0f), new Vector2(64f, 68f),
                    RetroTerminalVisuals.TileSurfaceHover, RetroTerminalVisuals.Teal);
                w.priorityIcon = w.priorityBtn.transform.Find("Icon")?.GetComponent<Image>();
                w.priorityBtn.onClick.AddListener(() =>
                {
                    captured.CyclePowerPriority();
                    RetroTerminalVisuals.PlayConfirm();
                    RefreshAll();
                });

                // Compact Upgrade button (Icon + Cost)
                w.upgradeBtn = CreateIconTextButton(row.transform, "UpgradeBtn", "icon_upgrade", "180",
                    new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), RetroTerminalVisuals.AmberDim, RetroTerminalVisuals.Amber, 22f, 26f);
                RectTransform upgRt = w.upgradeBtn.GetComponent<RectTransform>();
                upgRt.pivot = new Vector2(1f, 0.5f);
                upgRt.anchoredPosition = new Vector2(-232f, 0f);
                upgRt.sizeDelta = new Vector2(144f, 68f);
                w.upgradeBtnText = w.upgradeBtn.GetComponentInChildren<TextMeshProUGUI>();
                w.upgradeBtn.onClick.AddListener(() =>
                {
                    UpgradeTrackSO track = captured.IndividualUpgradeTrack;
                    int nextCost = track != null ? track.GetCostForNextLevel(captured.IndividualUpgradeLevel) : -1;
                    int curCr = EconomyManager.Instance != null ? EconomyManager.Instance.CurrentCredits : 0;
                    if (nextCost < 0 || curCr < nextCost || captured.IsConversionPaused)
                    {
                        RetroTerminalVisuals.PlayDenied();
                        return;
                    }

                    OpenConfirmModal(
                        $"UPGRADE {StripSizeTag(captured.DisplayLabel)}?",
                        $"-{nextCost} CR",
                        RetroTerminalVisuals.Amber,
                        "icon_upgrade",
                        () =>
                        {
                            if (captured.TryUpgradeIndividual()) RetroTerminalVisuals.PlayConfirm();
                            else RetroTerminalVisuals.PlayDenied();
                        });
                });

                // Convert Standard -> Large (or Cancel 75% refund while converting)
                w.convertBtn = CreateTextRoundedButton(row.transform, "ConvertBtn", "LRG",
                    new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), RetroTerminalVisuals.TealDim, RetroTerminalVisuals.Teal, 20f);
                RectTransform convRt = w.convertBtn.GetComponent<RectTransform>();
                convRt.pivot = new Vector2(1f, 0.5f);
                convRt.anchoredPosition = new Vector2(-78f, 0f);
                convRt.sizeDelta = new Vector2(144f, 68f);
                w.convertBtnText = w.convertBtn.GetComponentInChildren<TextMeshProUGUI>();
                w.convertBtn.onClick.AddListener(() =>
                {
                    if (GridBuildingManager.Instance == null || capturedPlaced == null)
                    {
                        RetroTerminalVisuals.PlayDenied();
                        return;
                    }

                    if (capturedPlaced.IsConverting)
                    {
                        int refund = EconomyManager.Instance != null
                            ? EconomyManager.Instance.CalculateUpgradeCancelRefund(capturedPlaced.ConversionCostPaid, capturedPlaced.ConversionProgress01)
                            : 0;
                        OpenConfirmModal(
                            "CANCEL CONVERT?",
                            $"+{refund} CR",
                            RetroTerminalVisuals.Coral,
                            "icon_alert",
                            () =>
                            {
                                if (GridBuildingManager.Instance.TryCancelConversion(capturedPlaced, out _)) RetroTerminalVisuals.PlayTick();
                                else RetroTerminalVisuals.PlayDenied();
                            });
                    }
                    else
                    {
                        int convCost = GridBuildingManager.Instance.GetConversionCost(capturedPlaced);
                        int curCr = EconomyManager.Instance != null ? EconomyManager.Instance.CurrentCredits : 0;
                        if (!capturedPlaced.CanConvertToLarge || curCr < convCost)
                        {
                            RetroTerminalVisuals.PlayDenied();
                            return;
                        }
                        OpenConfirmModal(
                            $"CONVERT {StripSizeTag(capturedPlaced.DisplayLabel)}?",
                            $"-{convCost} CR",
                            RetroTerminalVisuals.Teal,
                            "icon_drill",
                            () =>
                            {
                                if (GridBuildingManager.Instance.TryStartConversion(capturedPlaced, out _)) RetroTerminalVisuals.PlayConfirm();
                                else RetroTerminalVisuals.PlayDenied();
                            });
                    }
                });

                // Demolish icon button (opens confirmation modal)
                w.demolishBtn = CreateIconSquareButton(row.transform, "DemolishBtn", "icon_close",
                    new Vector2(1f, 0.5f), new Vector2(-36f, 0f), new Vector2(64f, 68f),
                    RetroTerminalVisuals.CoralDim, RetroTerminalVisuals.Coral);
                w.demolishBtn.onClick.AddListener(() =>
                {
                    if (capturedPlaced != null && capturedPlaced.CanDemolishNow)
                    {
                        OpenConfirmModal(
                            $"REMOVE {StripSizeTag(capturedPlaced.DisplayLabel)}?",
                            $"+{capturedPlaced.CalculateDemolitionRefund()} CR",
                            RetroTerminalVisuals.Coral,
                            "icon_alert",
                            () =>
                            {
                                if (GridBuildingManager.Instance != null
                                    && GridBuildingManager.Instance.TryDemolishFacility(capturedPlaced, out _, out _))
                                {
                                    RetroTerminalVisuals.PlayConfirm();
                                }
                                else
                                {
                                    RetroTerminalVisuals.PlayDenied();
                                }
                            });
                    }
                    else
                    {
                        RetroTerminalVisuals.PlayDenied();
                    }
                });

                m_facilityButtons.Add(w.priorityBtn);
                m_facilityButtons.Add(w.upgradeBtn);
                m_facilityButtons.Add(w.convertBtn);
                m_facilityButtons.Add(w.demolishBtn);
                m_facilityRows.Add(w);
            }

            if (m_activeTab == 2) RebuildActiveNavList();
        }

        private static void CreateInlineStat(Transform parent, string name, string iconName, float anchorX, Color color, out TextMeshProUGUI textRef)
        {
            GameObject grp = CreateRect(parent, name, new Vector2(anchorX, 0.5f), new Vector2(anchorX, 0.5f), new Vector2(0f, -26f), new Vector2(142f, 26f));
            CreateIcon(grp.transform, "Icon", iconName, new Vector2(0f, 0.5f), new Vector2(30f, 30f), color)
                .rectTransform.anchoredPosition = new Vector2(18f, 0f);
            textRef = CreateText(grp.transform, "Val", "0", 26f, FontStyles.Bold, color,
                new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(44f, 0f), Vector2.zero, TextAlignmentOptions.Left);
        }

        // =====================================================================
        // TAB 3: ZONES (Expansion Zones & Automated Excavation)
        // =====================================================================
        private GameObject BuildZonesTab(Transform parent)
        {
            GameObject page = CreateRect(parent, "Tab_Zones", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            GameObject scrollObj = CreateRect(page.transform, "ZoneScroll", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            ScrollRect scroll = scrollObj.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.scrollSensitivity = 36f;

            GameObject viewport = CreateRect(scrollObj.transform, "Viewport", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            viewport.AddComponent<Image>().color = Color.clear;
            viewport.AddComponent<RectMask2D>();
            scroll.viewport = viewport.GetComponent<RectTransform>();

            GameObject content = CreateRect(viewport.transform, "Content", new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            m_zoneListRoot = content.GetComponent<RectTransform>();
            m_zoneListRoot.pivot = new Vector2(0.5f, 1f);

            VerticalLayoutGroup layout = content.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 14f;
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            ContentSizeFitter fitter = content.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scroll.content = m_zoneListRoot;
            return page;
        }

        private void RebuildZoneRows()
        {
            if (m_zoneListRoot == null) return;

            if (m_focusRingObj != null && m_canvasObj != null)
            {
                m_focusRingObj.transform.SetParent(m_canvasObj.transform, false);
                m_focusRingObj.SetActive(false);
            }

            for (int i = 0; i < m_zoneRows.Count; i++)
            {
                if (m_zoneRows[i].root != null) Destroy(m_zoneRows[i].root);
            }
            m_zoneRows.Clear();
            m_zoneButtons.Clear();

            if (ExcavationManager.Instance == null) return;
            IReadOnlyList<BuildZoneGrid> zones = ExcavationManager.Instance.Zones;

            for (int i = 0; i < zones.Count; i++)
            {
                BuildZoneGrid zone = zones[i];
                if (zone == null) continue;

                GameObject row = new GameObject($"Zone_{zone.ZoneId}", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
                row.transform.SetParent(m_zoneListRoot, false);
                row.GetComponent<LayoutElement>().preferredHeight = 148f;
                row.GetComponent<Image>().color = Color.clear;

                CreatePanel(row.transform, "Rule", new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, 2f), RetroTerminalVisuals.DividerLine).raycastTarget = false;

                ZoneRowWidgets w = new ZoneRowWidgets { root = row, zone = zone };

                w.badgeBg = CreateRoundedPanel(row.transform, "Badge",
                    new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(4f, -42f), new Vector2(88f, 42f), RetroTerminalVisuals.TileSurfaceHover);
                CreateIcon(w.badgeBg.transform, "ZoneIcon", zone.IsUnlocked ? "icon_overview" : "icon_lock",
                    new Vector2(0.5f, 0.5f), new Vector2(48f, 48f), zone.IsUnlocked ? RetroTerminalVisuals.MintGreen : RetroTerminalVisuals.Amber);

                w.titleText = CreateText(row.transform, "Title", zone.DisplayName.ToUpperInvariant(), 28f, FontStyles.Bold, RetroTerminalVisuals.CreamInk,
                    new Vector2(0f, 0.54f), new Vector2(0.46f, 0.90f), new Vector2(110f, 0f), Vector2.zero, TextAlignmentOptions.Left);

                w.statusPillBg = CreateRoundedPanel(row.transform, "StatusPill",
                    new Vector2(0f, 0.22f), new Vector2(0f, 0.22f), new Vector2(110f, -18f), new Vector2(214f, 18f), RetroTerminalVisuals.MutedInk);
                w.statusText = CreateText(w.statusPillBg.transform, "Text", "LOCK", 17f, FontStyles.Bold, RetroTerminalVisuals.DarkInk,
                    Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, TextAlignmentOptions.Center);

                CreateInlineStat(row.transform, "Slots", "icon_drill", 0.44f, RetroTerminalVisuals.CreamInk, out w.slotText);
                CreateInlineStat(row.transform, "Power", "icon_power", 0.57f, RetroTerminalVisuals.Teal, out w.powerText);

                GameObject barObj = CreateRect(row.transform, "ExcBar", new Vector2(0.22f, 0.14f), new Vector2(0.68f, 0.30f), Vector2.zero, Vector2.zero);
                w.progressBarRoot = barObj;
                w.progressSegs = CreateSegmentedBar(barObj.transform, "Segs", 10, 6f, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                barObj.SetActive(false);

                BuildZoneGrid capturedZone = zone;
                w.actionBtn = CreateTextRoundedButton(row.transform, "ActionBtn", "DIG",
                    new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), RetroTerminalVisuals.Amber, RetroTerminalVisuals.DarkInk, 24f);
                RectTransform aRt = w.actionBtn.GetComponent<RectTransform>();
                aRt.pivot = new Vector2(1f, 0.5f);
                aRt.anchoredPosition = new Vector2(-8f, 0f);
                aRt.sizeDelta = new Vector2(248f, 74f);
                w.actionBtnBg = w.actionBtn.GetComponent<Image>();
                w.actionBtnText = w.actionBtn.GetComponentInChildren<TextMeshProUGUI>();
                w.actionBtn.onClick.AddListener(() =>
                {
                    ExcavationManager mgr = ExcavationManager.Instance;
                    if (mgr == null || capturedZone.IsUnlocked)
                    {
                        RetroTerminalVisuals.PlayDenied();
                        return;
                    }

                    if (mgr.ActiveZone == capturedZone)
                    {
                        int refund = mgr.GetCurrentCancelRefund();
                        OpenConfirmModal(
                            "STOP EXCAVATION?",
                            $"+{refund} CR",
                            RetroTerminalVisuals.Coral,
                            "icon_alert",
                            () =>
                            {
                                if (mgr.TryCancelExcavation(out _)) RetroTerminalVisuals.PlayTick();
                                else RetroTerminalVisuals.PlayDenied();
                            });
                    }
                    else
                    {
                        int cost = capturedZone.Config != null ? capturedZone.Config.ExcavationCostCredits : 0;
                        int prevRefund = mgr.HasActiveExcavation ? mgr.GetCurrentCancelRefund() : 0;
                        int curCr = EconomyManager.Instance != null ? EconomyManager.Instance.CurrentCredits : 0;
                        if (curCr + prevRefund < cost)
                        {
                            RetroTerminalVisuals.PlayDenied();
                            return;
                        }
                        string title = mgr.HasActiveExcavation
                            ? $"MOVE TO {capturedZone.DisplayName.ToUpperInvariant()}?"
                            : $"EXCAVATE {capturedZone.DisplayName.ToUpperInvariant()}?";
                        string detail = prevRefund > 0 ? $"-{cost} CR (+{prevRefund})" : $"-{cost} CR";
                        OpenConfirmModal(
                            title,
                            detail,
                            RetroTerminalVisuals.Amber,
                            "icon_lock",
                            () =>
                            {
                                if (mgr.TryStartOrRelocateExcavation(capturedZone, out _)) RetroTerminalVisuals.PlayConfirm();
                                else RetroTerminalVisuals.PlayDenied();
                            });
                    }
                });

                m_zoneButtons.Add(w.actionBtn);
                m_zoneRows.Add(w);
            }

            if (m_activeTab == 3) RebuildActiveNavList();
        }

        private void BuildConfirmModal(Transform parent)
        {
            m_confirmModalObj = CreatePanel(parent, "ConfirmModalOverlay", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.02f, 0.04f, 0.06f, 0.86f)).gameObject;

            Image card = CreateRoundedPanel(m_confirmModalObj.transform, "ModalCard",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-300f, -172f), new Vector2(300f, 172f), RetroTerminalVisuals.TileSurface);

            m_confirmModalIcon = CreateIcon(card.transform, "AlertIcon", "icon_alert", new Vector2(0.5f, 0.80f), new Vector2(56f, 56f), RetroTerminalVisuals.Amber);

            m_confirmModalTitle = CreateText(card.transform, "Title", "CONFIRM?", 28f, FontStyles.Bold, RetroTerminalVisuals.CreamInk,
                new Vector2(0.06f, 0.52f), new Vector2(0.94f, 0.70f), Vector2.zero, Vector2.zero, TextAlignmentOptions.Center);

            m_confirmModalDetail = CreateText(card.transform, "Detail", "-0 CR", 34f, FontStyles.Bold, RetroTerminalVisuals.MintGreen,
                new Vector2(0.06f, 0.34f), new Vector2(0.94f, 0.52f), Vector2.zero, Vector2.zero, TextAlignmentOptions.Center);

            m_confirmYesBtn = CreateTextRoundedButton(card.transform, "ConfirmYes", "YES",
                new Vector2(0.08f, 0.08f), new Vector2(0.47f, 0.28f), RetroTerminalVisuals.Amber, RetroTerminalVisuals.DarkInk, 26f);
            m_confirmYesBg = m_confirmYesBtn.GetComponent<Image>();
            m_confirmYesBtn.onClick.AddListener(() =>
            {
                Action action = m_pendingConfirmAction;
                CloseConfirmModal();
                action?.Invoke();
                if (m_activeTab == 2) RebuildFacilityRows();
                else if (m_activeTab == 3) RebuildZoneRows();
                RefreshAll();
            });

            m_confirmNoBtn = CreateTextRoundedButton(card.transform, "ConfirmNo", "NO",
                new Vector2(0.53f, 0.08f), new Vector2(0.92f, 0.28f), RetroTerminalVisuals.TileSurfaceHover, RetroTerminalVisuals.CreamInk, 26f);
            m_confirmNoBtn.onClick.AddListener(() =>
            {
                RetroTerminalVisuals.PlayTick();
                CloseConfirmModal();
            });

            m_confirmModalObj.SetActive(false);
        }

        private void OpenConfirmModal(string title, string detail, Color accentColor, string iconName, Action onConfirm)
        {
            if (m_confirmModalObj == null) return;
            m_pendingConfirmAction = onConfirm;
            if (m_confirmModalTitle != null) m_confirmModalTitle.text = title;
            if (m_confirmModalDetail != null)
            {
                m_confirmModalDetail.text = detail;
                m_confirmModalDetail.color = accentColor;
            }
            if (m_confirmModalIcon != null)
            {
                m_confirmModalIcon.sprite = RetroTerminalVisuals.GetIcon(iconName);
                m_confirmModalIcon.color = accentColor;
            }
            if (m_confirmYesBg != null) m_confirmYesBg.color = accentColor;

            m_confirmModalObj.SetActive(true);
            m_activeFocusButton = m_confirmNoBtn;
            UpdateFocusRing();
        }

        private void CloseConfirmModal()
        {
            m_pendingConfirmAction = null;
            if (m_confirmModalObj != null && m_confirmModalObj.activeSelf)
            {
                m_confirmModalObj.SetActive(false);
                m_activeFocusButton = FindFirstInteractableButton(m_activeNavButtons);
                UpdateFocusRing();
            }
        }

        // =====================================================================
        // TAB 4: TECH (Clean 2x2 Semiotic Tiles, Zero Corner Brackets)
        // =====================================================================
        private GameObject BuildUpgradesTab(Transform parent)
        {
            GameObject page = CreateRect(parent, "Tab_Tech", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            m_upgradeButtons.Clear();

            string[] icons = { "icon_silo", "icon_power", "icon_rate", "icon_drill" };
            string[] titles = { "STORAGE", "POWER", "OUTPUT", "EFFICIENCY" };
            Color[] accents = { RetroTerminalVisuals.CreamInk, RetroTerminalVisuals.Teal, RetroTerminalVisuals.MintGreen, RetroTerminalVisuals.Amber };
            Vector2[] mins = { new Vector2(0f, 0.525f), new Vector2(0.515f, 0.525f), new Vector2(0f, 0f), new Vector2(0.515f, 0f) };
            Vector2[] maxs = { new Vector2(0.485f, 1f), new Vector2(1f, 1f), new Vector2(0.485f, 0.475f), new Vector2(1f, 0.475f) };

            for (int i = 0; i < 4; i++)
            {
                int capturedIdx = i;
                Image tile = CreateRoundedPanel(page.transform, $"TechTile_{i}", mins[i], maxs[i], Vector2.zero, Vector2.zero, RetroTerminalVisuals.TileSurface);
                UpgradeTileWidgets w = new UpgradeTileWidgets();

                // Icon badge + single word title + level counter
                Image iconBadge = CreateRoundedPanel(tile.transform, "IconBadge",
                    new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -104f), new Vector2(104f, -24f), accents[i]);
                CreateIcon(iconBadge.transform, "Icon", icons[i], new Vector2(0.5f, 0.5f), new Vector2(52f, 52f), RetroTerminalVisuals.DarkInk);

                CreateText(tile.transform, "Title", titles[i], 28f, FontStyles.Bold, RetroTerminalVisuals.CreamInk,
                    new Vector2(0f, 1f), new Vector2(0.76f, 1f), new Vector2(126f, -72f), new Vector2(0f, -26f), TextAlignmentOptions.Left);

                w.levelText = CreateText(tile.transform, "Level", "0/4", 26f, FontStyles.Bold, accents[i],
                    new Vector2(0.74f, 1f), new Vector2(1f, 1f), new Vector2(0f, -72f), new Vector2(-24f, -26f), TextAlignmentOptions.Right);

                w.deltaText = CreateText(tile.transform, "Delta", "-", 28f, FontStyles.Bold, RetroTerminalVisuals.MintGreen,
                    new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(126f, -110f), new Vector2(-24f, -70f), TextAlignmentOptions.Left);

                // 4 bold level pips
                w.pips = CreateSegmentedBar(tile.transform, "Pips", 4, 10f,
                    new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(24f, 108f), new Vector2(-24f, 134f));

                // Install button (Icon + Cost)
                w.installBtn = CreateIconTextButton(tile.transform, "InstallBtn", "icon_credits", "0",
                    new Vector2(0f, 0f), new Vector2(1f, 0f), RetroTerminalVisuals.Amber, RetroTerminalVisuals.DarkInk, 26f, 34f);
                RectTransform btnRt = w.installBtn.GetComponent<RectTransform>();
                btnRt.offsetMin = new Vector2(24f, 22f);
                btnRt.offsetMax = new Vector2(-24f, 88f);
                w.installBtnText = w.installBtn.GetComponentInChildren<TextMeshProUGUI>();
                w.installBtn.onClick.AddListener(() => TriggerGlobalUpgrade(capturedIdx));

                m_upgradeTiles[i] = w;
                m_upgradeButtons.Add(w.installBtn);
            }

            return page;
        }

        private void RebuildActiveNavList()
        {
            m_activeNavButtons.Clear();
            switch (m_activeTab)
            {
                case 0: m_activeNavButtons.AddRange(m_overviewButtons); break;
                case 1: m_activeNavButtons.AddRange(m_marketButtons); break;
                case 2: m_activeNavButtons.AddRange(m_facilityButtons); break;
                case 3: m_activeNavButtons.AddRange(m_zoneButtons); break;
                case 4: m_activeNavButtons.AddRange(m_upgradeButtons); break;
            }
        }

        // =====================================================================
        // REFRESH ALL DATA (ICON + NUMBER, ACCURATE STATUS BREAKDOWN)
        // =====================================================================
        private void RefreshAll()
        {
            int credits = EconomyManager.Instance != null ? EconomyManager.Instance.CurrentCredits : 0;
            int minCur = CentralStorage.Instance != null ? CentralStorage.Instance.CurrentMinerals : 0;
            int minMax = CentralStorage.Instance != null ? CentralStorage.Instance.MaxCapacity : 200;
            int reserved = CentralStorage.Instance != null ? CentralStorage.Instance.ReservedStock : 0;
            int sellable = CentralStorage.Instance != null ? CentralStorage.Instance.SellableAmount : 0;
            bool isFull = CentralStorage.Instance != null && CentralStorage.Instance.IsFull;
            int pUsed = PowerGridManager.Instance != null ? PowerGridManager.Instance.UsedPower : 0;
            int pCap = PowerGridManager.Instance != null ? PowerGridManager.Instance.TotalCapacity : 100;
            bool pFail = PowerGridManager.Instance != null && PowerGridManager.Instance.IsTotalPowerFailure;
            float totalRate = MiningManager.Instance != null ? MiningManager.Instance.TotalProductionRate : 0f;
            int unitPrice = EconomyManager.Instance != null && EconomyManager.Instance.Config != null
                ? EconomyManager.Instance.Config.RawMineralSellPrice : 10;

            float storageRatio = minMax > 0 ? Mathf.Clamp01((float)minCur / minMax) : 0f;
            float powerRatio = pCap > 0 ? Mathf.Clamp01((float)pUsed / pCap) : (pFail ? 1f : 0f);

            // Standby screen
            if (m_standbyCreditsText != null) m_standbyCreditsText.text = credits.ToString();
            if (m_standbyOreText != null) m_standbyOreText.text = $"{minCur}/{minMax}";
            if (m_standbyPowerText != null) m_standbyPowerText.text = $"{pUsed}/{pCap}";
            if (m_standbyEmblem != null) m_standbyEmblem.color = pFail ? RetroTerminalVisuals.Coral : (isFull ? RetroTerminalVisuals.Amber : RetroTerminalVisuals.Teal);
            UpdateSegmentedBar(m_standbyStorageSegs, storageRatio, isFull ? RetroTerminalVisuals.Amber : RetroTerminalVisuals.Teal);

            // Top bar
            if (m_topCreditsText != null) m_topCreditsText.text = credits.ToString();
            if (m_topOreText != null)
            {
                m_topOreText.text = $"{minCur}/{minMax}";
                m_topOreText.color = isFull ? RetroTerminalVisuals.Amber : RetroTerminalVisuals.CreamInk;
            }
            if (m_topOreIcon != null) m_topOreIcon.color = isFull ? RetroTerminalVisuals.Amber : RetroTerminalVisuals.CreamInk;
            if (m_topPowerText != null)
            {
                m_topPowerText.text = $"{pUsed}/{pCap}";
                m_topPowerText.color = pFail ? RetroTerminalVisuals.Coral : RetroTerminalVisuals.Teal;
            }
            if (m_topPowerIcon != null) m_topPowerIcon.color = pFail ? RetroTerminalVisuals.Coral : RetroTerminalVisuals.Teal;

            if (m_topStatusPillObj != null)
            {
                bool showAlert = pFail || isFull;
                m_topStatusPillObj.SetActive(showAlert);
                if (showAlert)
                {
                    m_topStatusPillBg.color = pFail ? RetroTerminalVisuals.Coral : RetroTerminalVisuals.Amber;
                    m_topStatusPillText.text = pFail ? "FAIL" : "FULL";
                }
            }

            // Tab 0: BASE (Overview)
            Color storCol = isFull ? RetroTerminalVisuals.Amber : RetroTerminalVisuals.CreamInk;
            Color pwrCol = pFail ? RetroTerminalVisuals.Coral : RetroTerminalVisuals.Teal;
            if (m_ovStorageBig != null) { m_ovStorageBig.text = $"{minCur}/{minMax}"; m_ovStorageBig.color = storCol; }
            if (m_ovStorageIcon != null) m_ovStorageIcon.color = storCol;
            UpdateSegmentedBar(m_ovStorageSegs, storageRatio, isFull ? RetroTerminalVisuals.Amber : RetroTerminalVisuals.Teal);

            if (m_ovPowerBig != null) { m_ovPowerBig.text = $"{pUsed}/{pCap}"; m_ovPowerBig.color = pwrCol; }
            if (m_ovPowerIcon != null) m_ovPowerIcon.color = pwrCol;
            UpdateSegmentedBar(m_ovPowerSegs, powerRatio, pwrCol);

            if (m_ovRateBig != null) m_ovRateBig.text = $"{totalRate:0.0}/s";

            int totalUnits = 0, activeUnits = 0, pausedOrAlertUnits = 0;
            if (MiningManager.Instance != null)
            {
                IReadOnlyList<MiningFacility> facs = MiningManager.Instance.Facilities;
                totalUnits = facs.Count;
                for (int i = 0; i < facs.Count; i++)
                {
                    if (facs[i] == null) continue;
                    if (facs[i].GetStatusText() == "PRODUCING") activeUnits++;
                    else pausedOrAlertUnits++;
                }
            }
            if (m_ovFleetTotalText != null) m_ovFleetTotalText.text = totalUnits.ToString();
            if (m_ovFleetActiveText != null) m_ovFleetActiveText.text = activeUnits.ToString();
            if (m_ovFleetPausedText != null) m_ovFleetPausedText.text = pausedOrAlertUnits.ToString();

            if (m_ovAlertPillBg != null && m_ovAlertIcon != null && m_ovAlertText != null)
            {
                if (pFail)
                {
                    m_ovAlertPillBg.color = RetroTerminalVisuals.CoralDim;
                    m_ovAlertIcon.sprite = RetroTerminalVisuals.GetIcon("icon_alert");
                    m_ovAlertIcon.color = RetroTerminalVisuals.Coral;
                    m_ovAlertText.text = "POWER FAIL";
                    m_ovAlertText.color = RetroTerminalVisuals.Coral;
                }
                else if (isFull)
                {
                    m_ovAlertPillBg.color = RetroTerminalVisuals.AmberDim;
                    m_ovAlertIcon.sprite = RetroTerminalVisuals.GetIcon("icon_alert");
                    m_ovAlertIcon.color = RetroTerminalVisuals.Amber;
                    m_ovAlertText.text = "FULL";
                    m_ovAlertText.color = RetroTerminalVisuals.Amber;
                }
                else
                {
                    m_ovAlertPillBg.color = RetroTerminalVisuals.TileSurface;
                    m_ovAlertIcon.sprite = RetroTerminalVisuals.GetIcon("icon_overview");
                    m_ovAlertIcon.color = RetroTerminalVisuals.MintGreen;
                    m_ovAlertText.text = "ONLINE";
                    m_ovAlertText.color = RetroTerminalVisuals.MintGreen;
                }
            }

            // Tab 1: TRADE (Market)
            if (m_mktSellableBig != null) m_mktSellableBig.text = sellable.ToString();
            if (m_mktUnitPriceText != null) m_mktUnitPriceText.text = unitPrice.ToString();
            if (m_mktReservedText != null) m_mktReservedText.text = reserved.ToString();
            if (m_mktReserveFill != null)
            {
                float resRatio = minMax > 0 ? Mathf.Clamp01((float)reserved / minMax) : 0f;
                m_mktReserveFill.anchorMax = new Vector2(resRatio, 1f);
            }
            if (m_mktSell10Payout != null) m_mktSell10Payout.text = $"+{Mathf.Min(10, sellable) * unitPrice}";
            if (m_mktSell50Payout != null) m_mktSell50Payout.text = $"+{Mathf.Min(50, sellable) * unitPrice}";
            if (m_mktSellAllPayout != null) m_mktSellAllPayout.text = $"+{sellable * unitPrice}";
            if (m_mktSell10Btn != null) m_mktSell10Btn.interactable = sellable > 0;
            if (m_mktSell50Btn != null) m_mktSell50Btn.interactable = sellable > 0;
            if (m_mktSellAllBtn != null) m_mktSellAllBtn.interactable = sellable > 0;

            // Tab 2: RIGS (Facilities)
            if (MiningManager.Instance != null && m_facilityRows.Count != MiningManager.Instance.Facilities.Count)
            {
                RebuildFacilityRows();
            }
            for (int i = 0; i < m_facilityRows.Count; i++)
            {
                FacilityRowWidgets w = m_facilityRows[i];
                if (w.facility == null) continue;

                w.titleText.text = StripSizeTag(w.facility.DisplayLabel);

                string st = w.facility.GetStatusText();
                string shortStatus = st == "PRODUCING" ? "ON" : (st == "CONVERTING" ? "CONV" : (st == "STORAGE FULL" ? "FULL" : (st == "DAMAGED" ? "DMG" : "OFF")));
                Color badgeCol = st == "PRODUCING"
                    ? RetroTerminalVisuals.MintGreen
                    : (st == "DAMAGED" ? RetroTerminalVisuals.Coral : (st == "CONVERTING" ? RetroTerminalVisuals.Teal : RetroTerminalVisuals.Amber));
                w.statusPillBg.color = badgeCol;
                w.statusText.text = shortStatus;

                w.rateText.text = $"{w.facility.CurrentEffectiveRate:0.0}";
                w.powerText.text = w.facility.PowerDraw.ToString();
                w.levelText.text = $"L{w.facility.IndividualUpgradeLevel}";

                if (w.priorityIcon != null)
                {
                    switch (w.facility.Priority)
                    {
                        case SpaceDorr.Building.PowerPriority.Critical:
                            w.priorityIcon.sprite = RetroTerminalVisuals.GetIcon("icon_prio_high");
                            w.priorityIcon.color = RetroTerminalVisuals.MintGreen;
                            break;
                        case SpaceDorr.Building.PowerPriority.High:
                            w.priorityIcon.sprite = RetroTerminalVisuals.GetIcon("icon_prio_med");
                            w.priorityIcon.color = RetroTerminalVisuals.Amber;
                            break;
                        default:
                            w.priorityIcon.sprite = RetroTerminalVisuals.GetIcon("icon_prio_low");
                            w.priorityIcon.color = RetroTerminalVisuals.MutedInk;
                            break;
                    }
                }

                UpgradeTrackSO track = w.facility.IndividualUpgradeTrack;
                int nextCost = track != null ? track.GetCostForNextLevel(w.facility.IndividualUpgradeLevel) : -1;
                if (nextCost < 0)
                {
                    w.upgradeBtnText.text = "MAX";
                    w.upgradeBtn.interactable = false;
                }
                else
                {
                    w.upgradeBtnText.text = nextCost.ToString();
                    w.upgradeBtn.interactable = credits >= nextCost && !w.facility.IsConversionPaused;
                }

                // Convert Standard -> Large button
                if (w.convertBtn != null && w.convertBtnText != null)
                {
                    PlacedFacility pf = w.placed;
                    if (pf != null && pf.IsConverting)
                    {
                        int pct = Mathf.RoundToInt(pf.ConversionProgress01 * 100f);
                        w.convertBtnText.text = $"{pct}% X";
                        w.convertBtn.interactable = true;
                    }
                    else if (pf != null && pf.CanConvertToLarge && GridBuildingManager.Instance != null)
                    {
                        int convCost = GridBuildingManager.Instance.GetConversionCost(pf);
                        w.convertBtnText.text = $"LRG {convCost}";
                        w.convertBtn.interactable = credits >= convCost;
                    }
                    else
                    {
                        w.convertBtnText.text = "MAX";
                        w.convertBtn.interactable = false;
                    }
                }

                if (w.demolishBtn != null)
                {
                    w.demolishBtn.interactable = w.placed != null && w.placed.CanDemolishNow;
                }
            }

            // Tab 3: ZONES (Expansion & Excavation)
            RefreshZoneRows(credits);

            // Tab 4: TECH (Upgrades 2x2)
            RefreshUpgradeTile(0, CentralStorage.Instance != null ? CentralStorage.Instance.CapacityUpgradeTrack : null,
                CentralStorage.Instance != null ? CentralStorage.Instance.CapacityUpgradeLevel : 0, credits, "", false, false);
            RefreshUpgradeTile(1, PowerGridManager.Instance != null ? PowerGridManager.Instance.GeneratorCapacityTrack : null,
                PowerGridManager.Instance != null ? PowerGridManager.Instance.GeneratorUpgradeLevel : 0, credits, " MW", false, false);
            RefreshUpgradeTile(2, MiningManager.Instance != null ? MiningManager.Instance.GlobalRateTrack : null,
                MiningManager.Instance != null ? MiningManager.Instance.GlobalRateLevel : 0, credits, "%", true, false);
            RefreshUpgradeTile(3, MiningManager.Instance != null ? MiningManager.Instance.GlobalPowerOptTrack : null,
                MiningManager.Instance != null ? MiningManager.Instance.GlobalPowerOptLevel : 0, credits, "%", true, true);

            EnsureValidFocus();
            if (IsAnyOpen) UpdateFocusRing();
        }

        private void RefreshZoneRows(int credits)
        {
            if (ExcavationManager.Instance == null) return;
            ExcavationManager mgr = ExcavationManager.Instance;

            if (m_zoneRows.Count != mgr.Zones.Count)
            {
                RebuildZoneRows();
            }

            for (int i = 0; i < m_zoneRows.Count; i++)
            {
                ZoneRowWidgets w = m_zoneRows[i];
                BuildZoneGrid z = w.zone;
                if (z == null) continue;

                bool isExcavating = mgr.ActiveZone == z;
                bool isPaused = isExcavating && mgr.IsPausedForPower;
                int cost = z.Config != null ? z.Config.ExcavationCostCredits : 0;
                int pwr = z.Config != null ? z.Config.ExcavationPowerDraw : 25;

                w.slotText.text = $"{z.CurrentMiningFacilityCount}/{z.MaxMiningFacilitySlots}";
                w.powerText.text = pwr.ToString();

                if (z.IsUnlocked)
                {
                    w.statusPillBg.color = RetroTerminalVisuals.MintGreen;
                    w.statusText.text = "OPEN";
                    w.progressBarRoot.SetActive(false);
                    w.actionBtnText.text = "OPEN";
                    w.actionBtnBg.color = RetroTerminalVisuals.TileSurface;
                    w.actionBtn.interactable = false;
                }
                else if (isExcavating)
                {
                    int pct = Mathf.RoundToInt(mgr.Progress01 * 100f);
                    int refund = mgr.GetCurrentCancelRefund();
                    w.statusPillBg.color = isPaused ? RetroTerminalVisuals.Coral : RetroTerminalVisuals.Amber;
                    w.statusText.text = isPaused ? "HOLD" : $"{pct}%";
                    w.progressBarRoot.SetActive(true);
                    UpdateSegmentedBar(w.progressSegs, mgr.Progress01, isPaused ? RetroTerminalVisuals.Coral : RetroTerminalVisuals.Teal);
                    w.actionBtnText.text = $"STOP +{refund}";
                    w.actionBtnBg.color = RetroTerminalVisuals.CoralDim;
                    w.actionBtn.interactable = true;
                }
                else
                {
                    int prevRefund = mgr.HasActiveExcavation ? mgr.GetCurrentCancelRefund() : 0;
                    w.statusPillBg.color = RetroTerminalVisuals.MutedInk;
                    w.statusText.text = "LOCK";
                    w.progressBarRoot.SetActive(false);
                    w.actionBtnText.text = mgr.HasActiveExcavation ? $"MOVE {cost}" : $"DIG {cost}";
                    w.actionBtnBg.color = RetroTerminalVisuals.Amber;
                    w.actionBtn.interactable = (credits + prevRefund) >= cost;
                }
            }
        }

        private void RefreshUpgradeTile(int index, UpgradeTrackSO track, int currentLevel, int credits, string suffix, bool isPercent, bool isNegative)
        {
            UpgradeTileWidgets w = m_upgradeTiles[index];
            if (w == null) return;

            if (track == null)
            {
                w.levelText.text = "-";
                w.deltaText.text = "NONE";
                w.installBtnText.text = "-";
                w.installBtn.interactable = false;
                UpdateSegmentedBar(w.pips, 0f, RetroTerminalVisuals.MutedInk);
                return;
            }

            int maxLv = Mathf.Max(1, track.MaxLevel);
            w.levelText.text = $"{currentLevel}/{track.MaxLevel}";
            UpdateSegmentedBar(w.pips, Mathf.Clamp01((float)currentLevel / maxLv), RetroTerminalVisuals.Teal);

            int nextCost = track.GetCostForNextLevel(currentLevel);
            string sign = isNegative ? "-" : "+";
            if (nextCost < 0)
            {
                float bonus = track.GetBonusAtLevel(currentLevel);
                w.deltaText.text = isPercent
                    ? $"{sign}{Mathf.RoundToInt(bonus * 100f)}{suffix}"
                    : $"{sign}{Mathf.RoundToInt(bonus)}{suffix}";
                w.installBtnText.text = "MAX";
                w.installBtn.interactable = false;
            }
            else
            {
                float bonus = track.GetBonusAtLevel(currentLevel + 1);
                w.deltaText.text = isPercent
                    ? $"{sign}{Mathf.RoundToInt(bonus * 100f)}{suffix}"
                    : $"{sign}{Mathf.RoundToInt(bonus)}{suffix}";
                w.installBtnText.text = nextCost.ToString();
                w.installBtn.interactable = credits >= nextCost;
            }
        }

        private void TriggerGlobalUpgrade(int index)
        {
            string title = "TECH";
            UpgradeTrackSO track = null;
            int currentLevel = 0;
            Action execute = null;

            switch (index)
            {
                case 0:
                    title = "STORAGE";
                    if (CentralStorage.Instance != null)
                    {
                        track = CentralStorage.Instance.CapacityUpgradeTrack;
                        currentLevel = CentralStorage.Instance.CapacityUpgradeLevel;
                        execute = () =>
                        {
                            if (CentralStorage.Instance.TryUpgradeCapacity()) RetroTerminalVisuals.PlayConfirm();
                            else RetroTerminalVisuals.PlayDenied();
                        };
                    }
                    break;
                case 1:
                    title = "POWER";
                    if (PowerGridManager.Instance != null)
                    {
                        track = PowerGridManager.Instance.GeneratorCapacityTrack;
                        currentLevel = PowerGridManager.Instance.GeneratorUpgradeLevel;
                        execute = () =>
                        {
                            if (PowerGridManager.Instance.TryUpgradeGeneratorCapacity()) RetroTerminalVisuals.PlayConfirm();
                            else RetroTerminalVisuals.PlayDenied();
                        };
                    }
                    break;
                case 2:
                    title = "OUTPUT";
                    if (MiningManager.Instance != null)
                    {
                        track = MiningManager.Instance.GlobalRateTrack;
                        currentLevel = MiningManager.Instance.GlobalRateLevel;
                        execute = () =>
                        {
                            if (MiningManager.Instance.TryUpgradeGlobalRate()) RetroTerminalVisuals.PlayConfirm();
                            else RetroTerminalVisuals.PlayDenied();
                        };
                    }
                    break;
                case 3:
                    title = "EFFICIENCY";
                    if (MiningManager.Instance != null)
                    {
                        track = MiningManager.Instance.GlobalPowerOptTrack;
                        currentLevel = MiningManager.Instance.GlobalPowerOptLevel;
                        execute = () =>
                        {
                            if (MiningManager.Instance.TryUpgradeGlobalPowerOpt()) RetroTerminalVisuals.PlayConfirm();
                            else RetroTerminalVisuals.PlayDenied();
                        };
                    }
                    break;
            }

            int nextCost = track != null ? track.GetCostForNextLevel(currentLevel) : -1;
            int curCr = EconomyManager.Instance != null ? EconomyManager.Instance.CurrentCredits : 0;
            if (execute == null || nextCost < 0 || curCr < nextCost)
            {
                RetroTerminalVisuals.PlayDenied();
                return;
            }

            OpenConfirmModal($"UPGRADE {title}?", $"-{nextCost} CR", RetroTerminalVisuals.Amber, "icon_upgrade", execute);
        }

        private void AdjustReserved(int delta)
        {
            if (CentralStorage.Instance == null) return;
            CentralStorage.Instance.SetReservedStock(CentralStorage.Instance.ReservedStock + delta);
            RetroTerminalVisuals.PlayTick();
            RefreshAll();
        }

        private void SellMinerals(int amount)
        {
            if (CentralStorage.Instance == null) return;
            if (CentralStorage.Instance.TrySellMinerals(amount, out int sold, out int earned))
            {
                RetroTerminalVisuals.PlayConfirm();
                if (m_mktToastIcon != null) m_mktToastIcon.color = RetroTerminalVisuals.MintGreen;
                if (m_mktToastText != null)
                {
                    m_mktToastText.text = $"+{earned}";
                    m_mktToastText.color = RetroTerminalVisuals.MintGreen;
                }
            }
            else
            {
                RetroTerminalVisuals.PlayDenied();
                if (m_mktToastIcon != null) m_mktToastIcon.color = RetroTerminalVisuals.Coral;
                if (m_mktToastText != null)
                {
                    m_mktToastText.text = "EMPTY";
                    m_mktToastText.color = RetroTerminalVisuals.Coral;
                }
            }
            RefreshAll();
        }

        private static string StripSizeTag(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "RIG";
            int idx = raw.IndexOf(" (");
            return idx > 0 ? raw.Substring(0, idx).Trim() : raw.Trim();
        }

        // =====================================================================
        // PRIMITIVE BUILDERS
        // =====================================================================
        private static Image[] CreateSegmentedBar(Transform parent, string name, int count, float spacing,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            GameObject row = CreateRect(parent, name, anchorMin, anchorMax, offsetMin, offsetMax);
            HorizontalLayoutGroup hlg = row.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = spacing;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            Image[] segs = new Image[count];
            for (int i = 0; i < count; i++)
            {
                GameObject seg = new GameObject($"Seg_{i}", typeof(RectTransform), typeof(Image));
                seg.transform.SetParent(row.transform, false);
                Image img = seg.GetComponent<Image>();
                img.sprite = RetroTerminalVisuals.RoundedBadgeSprite;
                img.type = Image.Type.Sliced;
                img.color = RetroTerminalVisuals.UnlitSeg;
                img.raycastTarget = false;
                segs[i] = img;
            }
            return segs;
        }

        private static void UpdateSegmentedBar(Image[] segs, float ratio01, Color activeColor)
        {
            if (segs == null || segs.Length == 0) return;
            int litCount = Mathf.RoundToInt(Mathf.Clamp01(ratio01) * segs.Length);
            for (int i = 0; i < segs.Length; i++)
            {
                if (segs[i] != null)
                {
                    segs[i].color = i < litCount ? activeColor : RetroTerminalVisuals.UnlitSeg;
                }
            }
        }

        private static Button CreateIconSquareButton(Transform parent, string name, string iconName,
            Vector2 anchor, Vector2 anchoredPos, Vector2 size, Color bgCol, Color iconCol)
        {
            GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            obj.transform.SetParent(parent, false);
            RectTransform rt = obj.GetComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            Image bg = obj.GetComponent<Image>();
            bg.sprite = RetroTerminalVisuals.RoundedBadgeSprite;
            bg.type = Image.Type.Sliced;
            bg.color = bgCol;

            Button btn = obj.GetComponent<Button>();
            btn.targetGraphic = bg;
            Navigation nav = btn.navigation;
            nav.mode = Navigation.Mode.None;
            btn.navigation = nav;

            CreateIcon(obj.transform, "Icon", iconName, new Vector2(0.5f, 0.5f), size * 0.58f, iconCol);
            return btn;
        }

        private static Button CreateTextRoundedButton(Transform parent, string name, string label,
            Vector2 anchorMin, Vector2 anchorMax, Color bgCol, Color textCol, float fontSize)
        {
            GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            obj.transform.SetParent(parent, false);
            RectTransform rt = obj.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            Image bg = obj.GetComponent<Image>();
            bg.sprite = RetroTerminalVisuals.RoundedBadgeSprite;
            bg.type = Image.Type.Sliced;
            bg.color = bgCol;

            Button btn = obj.GetComponent<Button>();
            btn.targetGraphic = bg;
            Navigation nav = btn.navigation;
            nav.mode = Navigation.Mode.None;
            btn.navigation = nav;

            CreateText(obj.transform, "Text", label, fontSize, FontStyles.Bold, textCol,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, TextAlignmentOptions.Center);
            return btn;
        }

        private static Button CreateIconTextButton(Transform parent, string name, string iconName, string label,
            Vector2 anchorMin, Vector2 anchorMax, Color bgCol, Color fgCol, float fontSize, float iconSize)
        {
            GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            obj.transform.SetParent(parent, false);
            RectTransform rt = obj.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            Image bg = obj.GetComponent<Image>();
            bg.sprite = RetroTerminalVisuals.RoundedBadgeSprite;
            bg.type = Image.Type.Sliced;
            bg.color = bgCol;

            Button btn = obj.GetComponent<Button>();
            btn.targetGraphic = bg;
            Navigation nav = btn.navigation;
            nav.mode = Navigation.Mode.None;
            btn.navigation = nav;

            HorizontalLayoutGroup hlg = obj.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(10, 10, 6, 6);
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.spacing = 8f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            GameObject iconObj = new GameObject("Icon", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            iconObj.transform.SetParent(obj.transform, false);
            iconObj.GetComponent<RectTransform>().sizeDelta = new Vector2(iconSize, iconSize);
            LayoutElement ile = iconObj.GetComponent<LayoutElement>();
            ile.minWidth = iconSize;
            ile.minHeight = iconSize;
            ile.preferredWidth = iconSize;
            ile.preferredHeight = iconSize;
            ile.flexibleWidth = 0f;
            ile.flexibleHeight = 0f;
            Image iconImg = iconObj.GetComponent<Image>();
            iconImg.sprite = RetroTerminalVisuals.GetIcon(iconName);
            iconImg.preserveAspect = true;
            iconImg.color = fgCol;
            iconImg.raycastTarget = false;

            GameObject txtObj = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LayoutElement));
            txtObj.transform.SetParent(obj.transform, false);
            LayoutElement tle = txtObj.GetComponent<LayoutElement>();
            tle.flexibleWidth = 0f;
            tle.flexibleHeight = 0f;
            TextMeshProUGUI tmp = txtObj.GetComponent<TextMeshProUGUI>();
            tmp.text = label;
            tmp.fontSize = fontSize;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = fgCol;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Overflow;
            tmp.raycastTarget = false;
            return btn;
        }

        private static Image CreateIcon(Transform parent, string name, string iconName, Vector2 anchor, Vector2 size, Color color)
        {
            GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image));
            obj.transform.SetParent(parent, false);
            RectTransform rt = obj.GetComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = size;

            Image img = obj.GetComponent<Image>();
            img.sprite = RetroTerminalVisuals.GetIcon(iconName);
            img.preserveAspect = true;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        private static Image CreateRoundedPanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax, Color color)
        {
            Image img = CreatePanel(parent, name, anchorMin, anchorMax, offsetMin, offsetMax, color);
            img.sprite = RetroTerminalVisuals.RoundedBadgeSprite;
            img.type = Image.Type.Sliced;
            return img;
        }

        private static GameObject CreateRect(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            GameObject obj = new GameObject(name, typeof(RectTransform));
            obj.transform.SetParent(parent, false);
            RectTransform rt = obj.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            return obj;
        }

        private static Image CreatePanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax, Color color)
        {
            GameObject obj = CreateRect(parent, name, anchorMin, anchorMax, offsetMin, offsetMax);
            Image img = obj.AddComponent<Image>();
            img.color = color;
            return img;
        }

        private static TextMeshProUGUI CreateText(Transform parent, string name, string text, float size, FontStyles style, Color color,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax, TextAlignmentOptions align)
        {
            GameObject obj = CreateRect(parent, name, anchorMin, anchorMax, offsetMin, offsetMax);
            TextMeshProUGUI tmp = obj.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = align;
            tmp.raycastTarget = false;
            return tmp;
        }
    }
}
