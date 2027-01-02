using System.Collections.Generic;
using SpaceDorr.Core;
using SpaceDorr.Mining;
using SpaceDorr.Power;
using SpaceDorr.Progression;
using SpaceDorr.UI;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace SpaceDorr.Building
{
    /// <summary>
    /// Mengelola FPS Build Mode (penempatan fasilitas 1x1 / 2x2 dengan rotasi 90° &amp; ghost preview),
    /// konversi Standard -> Large (120 detik, pause produksi, cancel refund 75%),
    /// serta Demolition gratis (konfirmasi wajib, Instant Grid Release, Separate Refund 50%).
    /// </summary>
    public class GridBuildingManager : MonoBehaviour
    {
        public static GridBuildingManager Instance { get; private set; }
        public static bool IsBuildModeActive { get; private set; }

        private static readonly int s_propBaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int s_propColor = Shader.PropertyToID("_Color");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            Instance = null;
            IsBuildModeActive = false;
        }

        [Header("Katalog Blueprint")]
        [SerializeField] private FacilityDefinitionSO[] m_buildableDefinitions;
        [SerializeField] private FacilityDefinitionSO m_largeDrillDefinition;
        [SerializeField] private UpgradeTrackSO m_individualUpgradeTrack;
        [SerializeField] private GameObject m_standardDrillPrefab;
        [SerializeField] private GameObject m_largeDrillPrefab;
        [SerializeField] private GameObject m_turretFallbackPrefab;
        [SerializeField] private float m_buildRayDistance = 28f;
        [SerializeField] private float m_conversionDurationOverride = 120f;

        // Build Mode state
        private int m_selectedBlueprintIndex;
        private int m_rotationSteps;
        private int m_nextFacilitySeq = 10;
        private BuildZoneGrid m_hoveredZone;
        private Vector2Int m_hoveredCell;
        private bool m_hasValidPlacement;
        private string m_placementStatus = "NO GRID";
        private PlacedFacility m_hoveredFacility;
        private PlacedFacility m_pendingDemolishTarget;

        // Ghost preview (hologram model 3D asli + pad footprint lantai)
        private GameObject m_ghostRoot;
        private GameObject m_ghostVisualInstance;
        private int m_builtGhostBlueprintIndex = -1;
        private GameObject m_footprintPadObj;
        private Material m_ghostMat;
        private Material m_footprintMat;

        // Active conversions
        private readonly List<PlacedFacility> m_activeConversions = new List<PlacedFacility>();

        // Minimalist Build Mode HUD
        private GameObject m_hudRoot;
        private Image[] m_chipBgImages;
        private TextMeshProUGUI[] m_chipLabels;
        private TextMeshProUGUI m_statusBadgeText;
        private TextMeshProUGUI m_controlsHintText;
        private GameObject m_confirmPillObj;
        private TextMeshProUGUI m_confirmPillText;
        private GameObject m_toastObj;
        private TextMeshProUGUI m_toastText;
        private float m_toastHideTime;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            IsBuildModeActive = false;

            BuildGhostObject();
            BuildModeHud();
            SetBuildMode(false);
        }

        private void OnEnable()
        {
            InputDeviceTracker.OnDeviceChanged += HandleInputDeviceChanged;
        }

        private void OnDisable()
        {
            InputDeviceTracker.OnDeviceChanged -= HandleInputDeviceChanged;
        }

        private void OnDestroy()
        {
            if (m_ghostMat != null) Destroy(m_ghostMat);
            if (m_footprintMat != null) Destroy(m_footprintMat);
            if (Instance == this)
            {
                Instance = null;
                IsBuildModeActive = false;
            }
        }

        private void Update()
        {
            InputDeviceTracker.Poll();
            TickActiveConversions(Time.deltaTime);

            if (m_toastObj != null && m_toastObj.activeSelf && Time.unscaledTime >= m_toastHideTime)
            {
                m_toastObj.SetActive(false);
            }

            // Tutup Build Mode bila terminal dibuka
            if (IsBuildModeActive && ManagementConsoleUI.IsAnyOpen)
            {
                SetBuildMode(false);
                return;
            }

            if (ManagementConsoleUI.IsAnyOpen) return;

            HandleToggleInput();

            if (!IsBuildModeActive) return;

            HandleBuildModeInputs();
            if (!IsBuildModeActive) return;
            UpdatePlacementPreview();
            RefreshBuildHud();
        }

        public void SetBuildMode(bool active)
        {
            IsBuildModeActive = active;
            m_pendingDemolishTarget = null;
            m_hasValidPlacement = false;

            SetGhostVisible(false);
            if (m_hudRoot != null) m_hudRoot.SetActive(active);
            if (m_confirmPillObj != null) m_confirmPillObj.SetActive(false);

            UpdateAllZoneGridOverlays(active);

            if (!active)
            {
                m_hoveredZone = null;
                m_hoveredFacility = null;
            }
            else
            {
                RefreshControlsHint();
                RefreshBuildHud();
                RetroTerminalVisuals.PlayTick();
            }
        }

        public void ToggleBuildMode()
        {
            SetBuildMode(!IsBuildModeActive);
        }

        /// <summary>Biaya konversi Standard Drill menjadi Large Drill.</summary>
        public int GetConversionCost(PlacedFacility fac)
        {
            if (m_largeDrillDefinition == null) return 150;
            int baseCost = fac != null && fac.Definition != null ? fac.Definition.BuildCostCredits : 150;
            return Mathf.Max(150, m_largeDrillDefinition.BuildCostCredits - baseCost);
        }

        /// <summary>Durasi konversi Standard -> Large (detik).</summary>
        public float GetConversionDuration()
        {
            if (m_individualUpgradeTrack != null && m_individualUpgradeTrack.ConversionDurationSeconds > 1f)
            {
                return m_individualUpgradeTrack.ConversionDurationSeconds;
            }
            return Mathf.Max(1f, m_conversionDurationOverride);
        }

        /// <summary>
        /// Memulai konversi Standard -> Large pada fasilitas tambang.
        /// Menghentikan produksi sementara dan mereservasi area ekspansi 2x2.
        /// </summary>
        public bool TryStartConversion(PlacedFacility fac, out string reason)
        {
            if (fac == null || !fac.CanConvertToLarge)
            {
                reason = "INVALID";
                return false;
            }
            if (m_largeDrillDefinition == null)
            {
                reason = "NO DEF";
                return false;
            }
            if (fac.OwnerZone == null)
            {
                reason = "NO ZONE";
                return false;
            }

            int cost = GetConversionCost(fac);
            if (EconomyManager.Instance == null || !EconomyManager.Instance.CanAfford(cost))
            {
                reason = "LOW CR";
                return false;
            }

            if (!fac.OwnerZone.TryFindExpansionFootprint(
                    fac,
                    m_largeDrillDefinition.FootprintSize,
                    out Vector2Int expandedOrigin,
                    out reason))
            {
                return false;
            }

            EconomyManager.Instance.TrySpendCredits(cost);
            fac.OwnerZone.ReserveExpansionCells(fac, expandedOrigin, m_largeDrillDefinition.FootprintSize);
            fac.BeginConversion(
                m_largeDrillDefinition,
                cost,
                GetConversionDuration(),
                expandedOrigin,
                m_largeDrillDefinition.FootprintSize);

            MiningFacility mf = fac.GetComponent<MiningFacility>();
            if (mf != null)
            {
                mf.SetConversionPaused(true);
            }

            if (!m_activeConversions.Contains(fac))
            {
                m_activeConversions.Add(fac);
            }

            if (PowerGridManager.Instance != null)
            {
                PowerGridManager.Instance.NotifyConsumerChanged();
            }

            GameEvents.RaiseFacilityStateChanged(fac.InstanceId, mf == null || mf.IsOperational);
            reason = "CONVERTING";
            return true;
        }

        /// <summary>Membatalkan konversi berjalan dengan refund linear 75% (Floor).</summary>
        public bool TryCancelConversion(PlacedFacility fac, out int refundedCredits)
        {
            refundedCredits = 0;
            if (fac == null || !fac.IsConverting) return false;

            if (EconomyManager.Instance != null)
            {
                refundedCredits = EconomyManager.Instance.CalculateUpgradeCancelRefund(
                    fac.ConversionCostPaid,
                    fac.ConversionProgress01);
                if (refundedCredits > 0)
                {
                    EconomyManager.Instance.AddCredits(refundedCredits);
                }
            }

            if (fac.OwnerZone != null)
            {
                fac.OwnerZone.ReleaseExtraExpansionCells(fac);
            }

            fac.CancelConversion();
            m_activeConversions.Remove(fac);

            MiningFacility mf = fac.GetComponent<MiningFacility>();
            if (mf != null)
            {
                mf.SetConversionPaused(false);
            }

            if (PowerGridManager.Instance != null)
            {
                PowerGridManager.Instance.NotifyConsumerChanged();
            }

            GameEvents.RaiseFacilityStateChanged(fac.InstanceId, mf == null || mf.IsOperational);
            return true;
        }

        /// <summary>
        /// Membongkar fasilitas secara gratis dengan Instant Grid Release dan Separate Refund 50% (Floor).
        /// Fasilitas inti (CanBeDemolished == false) dan fasilitas yang sedang konversi ditolak.
        /// </summary>
        public bool TryDemolishFacility(PlacedFacility fac, out int refundedCredits, out string reason)
        {
            refundedCredits = 0;
            if (fac == null)
            {
                reason = "INVALID";
                return false;
            }
            if (!fac.CanBeDemolished)
            {
                reason = "CORE LOCK";
                return false;
            }
            if (fac.IsConverting)
            {
                reason = "CONVERTING";
                return false;
            }

            refundedCredits = fac.CalculateDemolitionRefund();
            string instanceId = fac.InstanceId;

            if (refundedCredits > 0 && EconomyManager.Instance != null)
            {
                EconomyManager.Instance.AddCredits(refundedCredits);
            }

            if (fac.OwnerZone != null)
            {
                fac.OwnerZone.UnregisterFacility(fac);
            }

            if (m_pendingDemolishTarget == fac) m_pendingDemolishTarget = null;
            if (m_hoveredFacility == fac) m_hoveredFacility = null;

            Destroy(fac.gameObject);
            GameEvents.RaiseFacilityStateChanged(instanceId, false);
            reason = "DEMOLISHED";
            return true;
        }

        private void HandleToggleInput()
        {
            Keyboard kb = Keyboard.current;
            Gamepad pad = InputDeviceTracker.GetActiveGamepad();

            bool togglePressed =
                (kb != null && kb.bKey.wasPressedThisFrame)
                || (pad != null && pad.dpad.down.wasPressedThisFrame);

            if (togglePressed)
            {
                ToggleBuildMode();
            }
        }

        private void HandleBuildModeInputs()
        {
            Keyboard kb = Keyboard.current;
            Mouse mouse = Mouse.current;
            Gamepad pad = InputDeviceTracker.GetActiveGamepad();

            bool cancelPressed =
                (kb != null && kb.escapeKey.wasPressedThisFrame)
                || (mouse != null && mouse.rightButton.wasPressedThisFrame)
                || (pad != null && pad.buttonEast.wasPressedThisFrame);

            // Jika sedang dalam mode konfirmasi demolish
            if (m_pendingDemolishTarget != null)
            {
                if (cancelPressed)
                {
                    m_pendingDemolishTarget = null;
                    RetroTerminalVisuals.PlayTick();
                    return;
                }

                bool confirmDemolish =
                    (mouse != null && mouse.leftButton.wasPressedThisFrame)
                    || (pad != null && pad.buttonSouth.wasPressedThisFrame);

                if (confirmDemolish)
                {
                    string label = m_pendingDemolishTarget.DisplayLabel;
                    if (TryDemolishFacility(m_pendingDemolishTarget, out int refund, out string reason))
                    {
                        RetroTerminalVisuals.PlayConfirm();
                        ShowToast($"REMOVED {label}  +{refund}", RetroTerminalVisuals.MintGreen);
                    }
                    else
                    {
                        RetroTerminalVisuals.PlayDenied();
                        ShowToast(reason, RetroTerminalVisuals.Coral);
                    }
                    m_pendingDemolishTarget = null;
                }
                return;
            }

            if (kb != null && kb.escapeKey.wasPressedThisFrame)
            {
                SetBuildMode(false);
                return;
            }
            if (pad != null && pad.buttonEast.wasPressedThisFrame)
            {
                SetBuildMode(false);
                return;
            }

            // Cycle blueprint
            int count = m_buildableDefinitions != null ? m_buildableDefinitions.Length : 0;
            if (count > 0)
            {
                if (kb != null)
                {
                    if (kb.digit1Key.wasPressedThisFrame) m_selectedBlueprintIndex = 0;
                    if (kb.digit2Key.wasPressedThisFrame && count > 1) m_selectedBlueprintIndex = 1;
                    if (kb.digit3Key.wasPressedThisFrame && count > 2) m_selectedBlueprintIndex = 2;
                }

                if (mouse != null)
                {
                    float scrollY = mouse.scroll.ReadValue().y;
                    if (scrollY > 0.1f)
                    {
                        m_selectedBlueprintIndex = (m_selectedBlueprintIndex + count - 1) % count;
                        RetroTerminalVisuals.PlayTick();
                    }
                    else if (scrollY < -0.1f)
                    {
                        m_selectedBlueprintIndex = (m_selectedBlueprintIndex + 1) % count;
                        RetroTerminalVisuals.PlayTick();
                    }
                }

                if (pad != null)
                {
                    if (pad.leftShoulder.wasPressedThisFrame)
                    {
                        m_selectedBlueprintIndex = (m_selectedBlueprintIndex + count - 1) % count;
                        RetroTerminalVisuals.PlayTick();
                    }
                    if (pad.rightShoulder.wasPressedThisFrame)
                    {
                        m_selectedBlueprintIndex = (m_selectedBlueprintIndex + 1) % count;
                        RetroTerminalVisuals.PlayTick();
                    }
                }
            }

            // Rotate 90°
            bool rotatePressed =
                (kb != null && kb.rKey.wasPressedThisFrame)
                || (pad != null && pad.buttonWest.wasPressedThisFrame);
            if (rotatePressed)
            {
                m_rotationSteps = (m_rotationSteps + 1) % 4;
                RetroTerminalVisuals.PlayTick();
            }

            // Quick Demolish aim request
            bool demolishPressed =
                (kb != null && kb.xKey.wasPressedThisFrame)
                || (pad != null && pad.buttonNorth.wasPressedThisFrame);
            if (demolishPressed && m_hoveredFacility != null)
            {
                if (m_hoveredFacility.CanDemolishNow)
                {
                    m_pendingDemolishTarget = m_hoveredFacility;
                    RetroTerminalVisuals.PlayTick();
                }
                else
                {
                    RetroTerminalVisuals.PlayDenied();
                    ShowToast(m_hoveredFacility.IsConverting ? "CONVERTING" : "CORE LOCK", RetroTerminalVisuals.Coral);
                }
                return;
            }

            // Place facility
            bool placePressed =
                (mouse != null && mouse.leftButton.wasPressedThisFrame)
                || (pad != null && pad.buttonSouth.wasPressedThisFrame);
            if (placePressed)
            {
                TryPlaceSelectedBlueprint();
            }
        }

        private void UpdatePlacementPreview()
        {
            if (!IsBuildModeActive)
            {
                SetGhostVisible(false);
                return;
            }

            m_hoveredZone = null;
            m_hoveredFacility = null;
            m_hasValidPlacement = false;
            m_placementStatus = "AIM GRID";

            Camera cam = Camera.main;
            if (cam == null)
            {
                SetGhostVisible(false);
                return;
            }

            Ray ray = new Ray(cam.transform.position, cam.transform.forward);
            RaycastHit[] hits = Physics.RaycastAll(ray, m_buildRayDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            if (hits.Length > 1)
            {
                System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            }

            for (int i = 0; i < hits.Length; i++)
            {
                PlacedFacility pf = hits[i].collider.GetComponentInParent<PlacedFacility>();
                if (pf != null && m_hoveredFacility == null)
                {
                    m_hoveredFacility = pf;
                }

                BuildZoneGrid zone = hits[i].collider.GetComponentInParent<BuildZoneGrid>();
                if (zone != null)
                {
                    m_hoveredZone = zone;
                    m_hoveredCell = zone.WorldToCell(hits[i].point);
                    break;
                }
            }

            FacilityDefinitionSO selectedDef = GetSelectedDefinition();
            if (m_hoveredZone == null || selectedDef == null)
            {
                SetGhostVisible(false);
                return;
            }

            Vector2Int rotSize = BuildZoneGrid.GetRotatedSize(selectedDef.FootprintSize, m_rotationSteps);
            bool gridOk = m_hoveredZone.CanPlace(selectedDef, m_hoveredCell, m_rotationSteps, out string reason);
            bool affordOk = EconomyManager.Instance == null || EconomyManager.Instance.CanAfford(selectedDef.BuildCostCredits);

            m_hasValidPlacement = gridOk && affordOk;
            m_placementStatus = !gridOk ? reason : (!affordOk ? "LOW CR" : "READY");

            if (m_builtGhostBlueprintIndex != m_selectedBlueprintIndex)
            {
                RebuildGhostForBlueprint(m_selectedBlueprintIndex);
            }

            bool showGhost = m_pendingDemolishTarget == null;
            Vector3 center = m_hoveredZone.CellToWorldCenter(m_hoveredCell, rotSize);
            Quaternion worldRot = m_hoveredZone.transform.rotation * Quaternion.Euler(0f, m_rotationSteps * 90f, 0f);

            if (m_ghostRoot != null)
            {
                m_ghostRoot.transform.SetPositionAndRotation(center, worldRot);
                m_ghostRoot.SetActive(showGhost);
            }

            if (m_footprintPadObj != null)
            {
                float sizeX = rotSize.x * m_hoveredZone.CellSize * 0.96f;
                float sizeZ = rotSize.y * m_hoveredZone.CellSize * 0.96f;
                m_footprintPadObj.transform.SetPositionAndRotation(
                    center + Vector3.up * 0.032f,
                    m_hoveredZone.transform.rotation * Quaternion.Euler(90f, 0f, 0f));
                m_footprintPadObj.transform.localScale = new Vector3(sizeX, sizeZ, 1f);
                m_footprintPadObj.SetActive(showGhost);
            }

            Color baseRgb = m_hasValidPlacement
                ? new Color(0.18f, 0.92f, 0.72f, 1f)
                : new Color(0.95f, 0.25f, 0.25f, 1f);

            if (m_ghostMat != null)
            {
                Color holoCol = new Color(baseRgb.r, baseRgb.g, baseRgb.b, 0.42f);
                m_ghostMat.SetColor(s_propBaseColor, holoCol);
                m_ghostMat.SetColor(s_propColor, holoCol);
            }
            if (m_footprintMat != null)
            {
                Color padCol = new Color(baseRgb.r, baseRgb.g, baseRgb.b, 0.22f);
                m_footprintMat.SetColor(s_propBaseColor, padCol);
                m_footprintMat.SetColor(s_propColor, padCol);
            }
        }

        private void TryPlaceSelectedBlueprint()
        {
            FacilityDefinitionSO def = GetSelectedDefinition();
            if (def == null || m_hoveredZone == null || !m_hasValidPlacement)
            {
                RetroTerminalVisuals.PlayDenied();
                ShowToast(m_placementStatus, RetroTerminalVisuals.Coral);
                return;
            }

            if (EconomyManager.Instance != null && !EconomyManager.Instance.TrySpendCredits(def.BuildCostCredits))
            {
                RetroTerminalVisuals.PlayDenied();
                ShowToast("LOW CR", RetroTerminalVisuals.Coral);
                return;
            }

            Vector2Int rotSize = BuildZoneGrid.GetRotatedSize(def.FootprintSize, m_rotationSteps);
            Vector3 worldCenter = m_hoveredZone.CellToWorldCenter(m_hoveredCell, rotSize);
            Quaternion worldRot = m_hoveredZone.transform.rotation * Quaternion.Euler(0f, m_rotationSteps * 90f, 0f);

            int seq = m_nextFacilitySeq++;
            string prefix = def.Category == FacilityCategory.Defense ? "turret" : "drill";
            string instanceId = $"{prefix}_{seq:00}";
            string label = def.Category == FacilityCategory.Defense ? $"TURRET-{seq:00}" : $"DRILL-{seq:00}";

            GameObject prefab = ResolvePrefabFor(def);
            GameObject instance = prefab != null
                ? Instantiate(prefab, worldCenter, worldRot)
                : CreateFallbackFacilityObject(def, worldCenter, worldRot);

            instance.name = label;

            PlacedFacility pf = instance.GetComponent<PlacedFacility>();
            if (pf == null) pf = instance.AddComponent<PlacedFacility>();
            pf.InitializeRuntime(def, instanceId, label, m_hoveredZone, m_hoveredCell, rotSize, m_rotationSteps, def.BuildCostCredits);
            m_hoveredZone.RegisterFacility(pf);

            if (def.Category == FacilityCategory.Mining)
            {
                MiningFacility mf = instance.GetComponent<MiningFacility>();
                if (mf == null) mf = instance.AddComponent<MiningFacility>();
                Transform spinner = FindChildContaining(instance.transform, "Drill", "Bit", "Spinner");
                Renderer lamp = FindLampRenderer(instance.transform);
                mf.ConfigureRuntime(def, m_individualUpgradeTrack, instanceId, label, seq, spinner, lamp);
            }

            AttachBillboardLabel(instance.transform, label, ComputeLabelHeight(instance.transform, def.Tier == FacilityTier.Large ? 5.6f : 4.4f));
            EnsureFacilityCollider(instance, def, rotSize, m_hoveredZone.CellSize);

            RetroTerminalVisuals.PlayConfirm();
            ShowToast($"BUILT {label}", RetroTerminalVisuals.MintGreen);
            GameEvents.RaiseFacilityStateChanged(instanceId, true);
        }

        private void TickActiveConversions(float dt)
        {
            for (int i = m_activeConversions.Count - 1; i >= 0; i--)
            {
                PlacedFacility pf = m_activeConversions[i];
                if (pf == null || !pf.IsConverting)
                {
                    m_activeConversions.RemoveAt(i);
                    continue;
                }

                if (pf.TickConversion(dt))
                {
                    CompleteFacilityConversion(pf);
                    m_activeConversions.RemoveAt(i);
                }
            }
        }

        private void CompleteFacilityConversion(PlacedFacility pf)
        {
            FacilityDefinitionSO targetDef = pf.ConversionTargetDef != null ? pf.ConversionTargetDef : m_largeDrillDefinition;
            Vector2Int newOrigin = pf.PendingExpandedOrigin;
            Vector2Int newSize = pf.PendingExpandedSize;
            int addedCost = pf.ConversionCostPaid;

            pf.CompleteConversion(targetDef, newOrigin, newSize, addedCost);

            if (pf.OwnerZone != null)
            {
                pf.OwnerZone.ReserveExpansionCells(pf, newOrigin, newSize);
                Vector3 newCenter = pf.OwnerZone.CellToWorldCenter(newOrigin, newSize);
                pf.transform.position = newCenter;
            }

            // Swap visual child to Large Drill prefab
            Transform visualRoot = pf.transform.Find("Visual");
            if (visualRoot != null)
            {
                Destroy(visualRoot.gameObject);
            }
            else
            {
                for (int i = pf.transform.childCount - 1; i >= 0; i--)
                {
                    Transform child = pf.transform.GetChild(i);
                    if (child.name == "FacilityLabel") continue;
                    Destroy(child.gameObject);
                }
            }

            GameObject largeVisual = m_largeDrillPrefab != null
                ? Instantiate(m_largeDrillPrefab, pf.transform)
                : CreateFallbackBoxVisual(pf.transform, new Color(0.92f, 0.48f, 0.20f), new Vector3(4.2f, 3.4f, 4.2f));
            largeVisual.name = "Visual";
            largeVisual.transform.localPosition = Vector3.zero;
            largeVisual.transform.localRotation = Quaternion.identity;

            MiningFacility mf = pf.GetComponent<MiningFacility>();
            if (mf != null)
            {
                Transform spinner = FindChildContaining(largeVisual.transform, "Drill", "Bit", "Spinner");
                Renderer lamp = FindLampRenderer(largeVisual.transform);
                mf.ApplyConvertedDefinition(targetDef, spinner, lamp);
                mf.SetConversionPaused(false);
            }

            if (pf.OwnerZone != null)
            {
                EnsureFacilityCollider(pf.gameObject, targetDef, newSize, pf.OwnerZone.CellSize);
            }

            AttachBillboardLabel(pf.transform, pf.DisplayLabel, ComputeLabelHeight(pf.transform, 5.8f));

            if (PowerGridManager.Instance != null)
            {
                PowerGridManager.Instance.NotifyConsumerChanged();
            }

            GameEvents.RaiseFacilityStateChanged(pf.InstanceId, mf == null || mf.IsOperational);
            RetroTerminalVisuals.PlayConfirm();
            ShowToast($"UPGRADED {pf.DisplayLabel}", RetroTerminalVisuals.MintGreen);
        }

        private FacilityDefinitionSO GetSelectedDefinition()
        {
            if (m_buildableDefinitions == null || m_buildableDefinitions.Length == 0) return null;
            m_selectedBlueprintIndex = Mathf.Clamp(m_selectedBlueprintIndex, 0, m_buildableDefinitions.Length - 1);
            return m_buildableDefinitions[m_selectedBlueprintIndex];
        }

        private GameObject ResolvePrefabFor(FacilityDefinitionSO def)
        {
            if (def.Prefab != null) return def.Prefab;
            if (def.Category == FacilityCategory.Mining)
            {
                return def.Tier == FacilityTier.Large ? m_largeDrillPrefab : m_standardDrillPrefab;
            }
            if (def.Category == FacilityCategory.Defense) return m_turretFallbackPrefab;
            return null;
        }

        private static GameObject CreateFallbackFacilityObject(FacilityDefinitionSO def, Vector3 pos, Quaternion rot)
        {
            GameObject root = new GameObject(def.DisplayName);
            root.transform.SetPositionAndRotation(pos, rot);
            Color col = def.Category == FacilityCategory.Defense
                ? new Color(0.28f, 0.72f, 0.90f)
                : (def.Tier == FacilityTier.Large ? new Color(0.92f, 0.48f, 0.20f) : new Color(0.90f, 0.68f, 0.20f));
            Vector3 size = def.Tier == FacilityTier.Large ? new Vector3(4.0f, 3.0f, 4.0f) : new Vector3(2.0f, 2.2f, 2.0f);
            GameObject vis = CreateFallbackBoxVisual(root.transform, col, size);
            vis.name = "Visual";
            return root;
        }

        private static GameObject CreateFallbackBoxVisual(Transform parent, Color color, Vector3 scale)
        {
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.transform.SetParent(parent, false);
            cube.transform.localPosition = new Vector3(0f, scale.y * 0.5f, 0f);
            cube.transform.localScale = scale;
            Collider c = cube.GetComponent<Collider>();
            if (c != null) Destroy(c);
            Renderer r = cube.GetComponent<Renderer>();
            if (r != null) r.material.color = color;
            return cube;
        }

        private static void EnsureFacilityCollider(GameObject root, FacilityDefinitionSO def, Vector2Int rotSize, float cellSize)
        {
            BoxCollider col = root.GetComponent<BoxCollider>();
            if (col == null) col = root.AddComponent<BoxCollider>();
            float height = def != null && def.Tier == FacilityTier.Large ? 3.4f : 2.5f;
            col.center = new Vector3(0f, height * 0.5f, 0f);
            col.size = new Vector3(rotSize.x * cellSize * 0.85f, height, rotSize.y * cellSize * 0.85f);
        }

        private static float ComputeLabelHeight(Transform root, float minFallback)
        {
            float maxTop = 0f;
            bool found = false;
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r == null) continue;
                if (r is ParticleSystemRenderer || r is LineRenderer || r is TrailRenderer) continue;
                if (r.GetComponent<TextMeshPro>() != null) continue;
                float top = r.bounds.max.y - root.position.y;
                if (!found || top > maxTop)
                {
                    maxTop = top;
                    found = true;
                }
            }
            return found ? Mathf.Max(minFallback, maxTop + 0.85f) : minFallback;
        }

        private static void AttachBillboardLabel(Transform parent, string text, float yOffset)
        {
            Transform existing = parent.Find("FacilityLabel");
            if (existing != null)
            {
                existing.localPosition = new Vector3(0f, yOffset, 0f);
                return;
            }
            GameObject lblObj = new GameObject("FacilityLabel");
            lblObj.transform.SetParent(parent, false);
            lblObj.transform.localPosition = new Vector3(0f, yOffset, 0f);
            TextMeshPro tmp = lblObj.AddComponent<TextMeshPro>();
            tmp.text = text;
            tmp.fontSize = 3.2f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            lblObj.AddComponent<WorldLabelBillboard>();
        }

        private static Transform FindChildContaining(Transform root, params string[] terms)
        {
            Transform[] all = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] == root) continue;
                string n = all[i].name;
                for (int t = 0; t < terms.Length; t++)
                {
                    if (n.IndexOf(terms[t], System.StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        return all[i];
                    }
                }
            }
            return null;
        }

        private static Renderer FindLampRenderer(Transform root)
        {
            Renderer[] all = root.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < all.Length; i++)
            {
                string n = all[i].name;
                if (n.IndexOf("Lamp", System.StringComparison.OrdinalIgnoreCase) >= 0
                    || n.IndexOf("Beacon", System.StringComparison.OrdinalIgnoreCase) >= 0
                    || n.IndexOf("Light", System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return all[i];
                }
            }
            return null;
        }

        private void BuildGhostObject()
        {
            m_ghostMat = CreateTransparentUnlitMaterial(new Color(0.18f, 0.92f, 0.72f, 0.42f), 3000);
            m_footprintMat = CreateTransparentUnlitMaterial(new Color(0.18f, 0.92f, 0.72f, 0.22f), 2995);

            m_ghostRoot = new GameObject("BuildGhostPreview");
            m_ghostRoot.layer = 2;
            m_ghostRoot.SetActive(false);

            m_footprintPadObj = GameObject.CreatePrimitive(PrimitiveType.Quad);
            m_footprintPadObj.name = "BuildGhostFootprintPad";
            m_footprintPadObj.layer = 2;
            Collider padCol = m_footprintPadObj.GetComponent<Collider>();
            if (padCol != null) Destroy(padCol);
            MeshRenderer padRen = m_footprintPadObj.GetComponent<MeshRenderer>();
            if (padRen != null)
            {
                padRen.sharedMaterial = m_footprintMat;
                padRen.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                padRen.receiveShadows = false;
            }
            m_footprintPadObj.SetActive(false);
        }

        private void RebuildGhostForBlueprint(int index)
        {
            m_builtGhostBlueprintIndex = index;
            if (m_ghostRoot == null) return;

            bool prevActive = m_ghostRoot.activeSelf;
            m_ghostRoot.SetActive(false);

            if (m_ghostVisualInstance != null)
            {
                Destroy(m_ghostVisualInstance);
                m_ghostVisualInstance = null;
            }

            FacilityDefinitionSO def = GetSelectedDefinition();
            if (def == null) return;

            GameObject prefab = ResolvePrefabFor(def);
            // Instansiasi di bawah parent nonaktif agar Awake/OnEnable MiningFacility tidak pernah jalan
            if (prefab != null)
            {
                m_ghostVisualInstance = Instantiate(prefab, m_ghostRoot.transform);
                m_ghostVisualInstance.transform.localPosition = Vector3.zero;
                m_ghostVisualInstance.transform.localRotation = Quaternion.identity;
            }
            else
            {
                Color col = def.Category == FacilityCategory.Defense
                    ? new Color(0.28f, 0.72f, 0.90f)
                    : (def.Tier == FacilityTier.Large ? new Color(0.92f, 0.48f, 0.20f) : new Color(0.90f, 0.68f, 0.20f));
                Vector3 size = def.Tier == FacilityTier.Large ? new Vector3(4.0f, 3.0f, 4.0f) : new Vector3(2.0f, 2.2f, 2.0f);
                m_ghostVisualInstance = CreateFallbackBoxVisual(m_ghostRoot.transform, col, size);
            }

            m_ghostVisualInstance.name = "GhostModel";

            // Nonaktifkan langsung sebelum Destroy agar aman bila m_ghostRoot diaktifkan pada frame yang sama
            MonoBehaviour[] behaviours = m_ghostVisualInstance.GetComponentsInChildren<MonoBehaviour>(true);
            for (int i = 0; i < behaviours.Length; i++)
            {
                if (behaviours[i] == null) continue;
                behaviours[i].enabled = false;
                Destroy(behaviours[i]);
            }

            Collider[] cols = m_ghostVisualInstance.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < cols.Length; i++)
            {
                if (cols[i] == null) continue;
                cols[i].enabled = false;
                Destroy(cols[i]);
            }

            Light[] lights = m_ghostVisualInstance.GetComponentsInChildren<Light>(true);
            for (int i = 0; i < lights.Length; i++)
            {
                if (lights[i] == null) continue;
                lights[i].enabled = false;
                Destroy(lights[i]);
            }

            AudioSource[] audios = m_ghostVisualInstance.GetComponentsInChildren<AudioSource>(true);
            for (int i = 0; i < audios.Length; i++)
            {
                if (audios[i] == null) continue;
                audios[i].enabled = false;
                Destroy(audios[i]);
            }

            ParticleSystem[] particles = m_ghostVisualInstance.GetComponentsInChildren<ParticleSystem>(true);
            for (int i = 0; i < particles.Length; i++)
            {
                if (particles[i] == null) continue;
                particles[i].Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                Destroy(particles[i]);
            }

            Transform[] transforms = m_ghostVisualInstance.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < transforms.Length; i++)
            {
                if (transforms[i] != null) transforms[i].gameObject.layer = 2;
            }

            Renderer[] renderers = m_ghostVisualInstance.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r == null) continue;
                int slotCount = Mathf.Max(1, r.sharedMaterials != null ? r.sharedMaterials.Length : 1);
                Material[] mats = new Material[slotCount];
                for (int m = 0; m < slotCount; m++) mats[m] = m_ghostMat;
                r.sharedMaterials = mats;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
            }

            m_ghostRoot.SetActive(prevActive);
        }

        private void SetGhostVisible(bool visible)
        {
            if (m_ghostRoot != null) m_ghostRoot.SetActive(visible);
            if (m_footprintPadObj != null) m_footprintPadObj.SetActive(visible);
        }

        private static Material CreateTransparentUnlitMaterial(Color color, int renderQueue)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            Material mat = new Material(shader);
            if (mat.HasProperty("_Surface"))
            {
                mat.SetFloat("_Surface", 1f);
                mat.SetFloat("_Blend", 0f);
                mat.SetOverrideTag("RenderType", "Transparent");
                mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_SrcBlendAlpha", (int)UnityEngine.Rendering.BlendMode.One);
                mat.SetInt("_DstBlendAlpha", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = renderQueue;
            }
            mat.SetColor(s_propBaseColor, color);
            mat.SetColor(s_propColor, color);
            return mat;
        }

        private static void UpdateAllZoneGridOverlays(bool visible)
        {
            if (ExcavationManager.Instance != null && ExcavationManager.Instance.Zones != null)
            {
                IReadOnlyList<BuildZoneGrid> zones = ExcavationManager.Instance.Zones;
                for (int i = 0; i < zones.Count; i++)
                {
                    if (zones[i] != null) zones[i].SetGridOverlayVisible(visible);
                }
                return;
            }

            BuildZoneGrid[] found = FindObjectsByType<BuildZoneGrid>(FindObjectsSortMode.None);
            for (int i = 0; i < found.Length; i++)
            {
                if (found[i] != null) found[i].SetGridOverlayVisible(visible);
            }
        }

        private void BuildModeHud()
        {
            GameObject canvasObj = new GameObject("BuildMode_HUD", typeof(Canvas), typeof(CanvasScaler));
            canvasObj.transform.SetParent(transform, false);
            Canvas canvas = canvasObj.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 55;
            CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            m_hudRoot = new GameObject("Root", typeof(RectTransform));
            m_hudRoot.transform.SetParent(canvasObj.transform, false);
            RectTransform rootRt = m_hudRoot.GetComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;

            int count = m_buildableDefinitions != null ? m_buildableDefinitions.Length : 0;
            m_chipBgImages = new Image[count];
            m_chipLabels = new TextMeshProUGUI[count];

            GameObject strip = new GameObject("BlueprintStrip", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            strip.transform.SetParent(m_hudRoot.transform, false);
            RectTransform sRt = strip.GetComponent<RectTransform>();
            sRt.anchorMin = new Vector2(0.5f, 0f);
            sRt.anchorMax = new Vector2(0.5f, 0f);
            sRt.pivot = new Vector2(0.5f, 0f);
            sRt.anchoredPosition = new Vector2(0f, 64f);
            sRt.sizeDelta = new Vector2(Mathf.Max(220f, count * 210f), 64f);

            HorizontalLayoutGroup hlg = strip.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 12f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            for (int i = 0; i < count; i++)
            {
                FacilityDefinitionSO def = m_buildableDefinitions[i];
                GameObject chip = new GameObject($"Chip_{i}", typeof(RectTransform), typeof(Image));
                chip.transform.SetParent(strip.transform, false);
                Image bg = chip.GetComponent<Image>();
                bg.sprite = RetroTerminalVisuals.RoundedBadgeSprite;
                bg.type = Image.Type.Sliced;
                bg.color = RetroTerminalVisuals.TileSurface;
                m_chipBgImages[i] = bg;

                GameObject lblObj = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
                lblObj.transform.SetParent(chip.transform, false);
                RectTransform lRt = lblObj.GetComponent<RectTransform>();
                lRt.anchorMin = Vector2.zero;
                lRt.anchorMax = Vector2.one;
                lRt.offsetMin = new Vector2(8f, 4f);
                lRt.offsetMax = new Vector2(-8f, -4f);
                TextMeshProUGUI tmp = lblObj.GetComponent<TextMeshProUGUI>();
                tmp.fontSize = 18f;
                tmp.fontStyle = FontStyles.Bold;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.color = RetroTerminalVisuals.CreamInk;
                string shortName = def != null ? (def.Category == FacilityCategory.Defense ? "TURRET" : (def.Tier == FacilityTier.Large ? "DRILL L" : "DRILL S")) : "UNIT";
                int cost = def != null ? def.BuildCostCredits : 0;
                tmp.text = $"{shortName}\n{cost}";
                m_chipLabels[i] = tmp;
            }

            // Status pill right above strip
            GameObject stObj = new GameObject("StatusText", typeof(RectTransform), typeof(TextMeshProUGUI));
            stObj.transform.SetParent(m_hudRoot.transform, false);
            RectTransform stRt = stObj.GetComponent<RectTransform>();
            stRt.anchorMin = new Vector2(0.5f, 0f);
            stRt.anchorMax = new Vector2(0.5f, 0f);
            stRt.pivot = new Vector2(0.5f, 0f);
            stRt.anchoredPosition = new Vector2(0f, 138f);
            stRt.sizeDelta = new Vector2(460f, 34f);
            m_statusBadgeText = stObj.GetComponent<TextMeshProUGUI>();
            m_statusBadgeText.fontSize = 20f;
            m_statusBadgeText.fontStyle = FontStyles.Bold;
            m_statusBadgeText.alignment = TextAlignmentOptions.Center;
            m_statusBadgeText.color = RetroTerminalVisuals.Teal;

            // Single-device dynamic control hints
            GameObject hintObj = new GameObject("ControlsHint", typeof(RectTransform), typeof(TextMeshProUGUI));
            hintObj.transform.SetParent(m_hudRoot.transform, false);
            RectTransform hRt = hintObj.GetComponent<RectTransform>();
            hRt.anchorMin = new Vector2(0.5f, 0f);
            hRt.anchorMax = new Vector2(0.5f, 0f);
            hRt.pivot = new Vector2(0.5f, 0f);
            hRt.anchoredPosition = new Vector2(0f, 22f);
            hRt.sizeDelta = new Vector2(960f, 32f);
            m_controlsHintText = hintObj.GetComponent<TextMeshProUGUI>();
            m_controlsHintText.fontSize = 17f;
            m_controlsHintText.fontStyle = FontStyles.Bold;
            m_controlsHintText.alignment = TextAlignmentOptions.Center;
            m_controlsHintText.color = RetroTerminalVisuals.MutedInk;

            // Pending Demolish confirmation pill
            m_confirmPillObj = new GameObject("ConfirmDemolishPill", typeof(RectTransform), typeof(Image));
            m_confirmPillObj.transform.SetParent(m_hudRoot.transform, false);
            RectTransform cpRt = m_confirmPillObj.GetComponent<RectTransform>();
            cpRt.anchorMin = new Vector2(0.5f, 0.5f);
            cpRt.anchorMax = new Vector2(0.5f, 0.5f);
            cpRt.pivot = new Vector2(0.5f, 0.5f);
            cpRt.anchoredPosition = new Vector2(0f, -110f);
            cpRt.sizeDelta = new Vector2(480f, 68f);
            Image cpBg = m_confirmPillObj.GetComponent<Image>();
            cpBg.sprite = RetroTerminalVisuals.RoundedBadgeSprite;
            cpBg.type = Image.Type.Sliced;
            cpBg.color = RetroTerminalVisuals.CoralDim;

            GameObject cptObj = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            cptObj.transform.SetParent(m_confirmPillObj.transform, false);
            RectTransform cptRt = cptObj.GetComponent<RectTransform>();
            cptRt.anchorMin = Vector2.zero;
            cptRt.anchorMax = Vector2.one;
            cptRt.offsetMin = new Vector2(12f, 4f);
            cptRt.offsetMax = new Vector2(-12f, -4f);
            m_confirmPillText = cptObj.GetComponent<TextMeshProUGUI>();
            m_confirmPillText.fontSize = 20f;
            m_confirmPillText.fontStyle = FontStyles.Bold;
            m_confirmPillText.alignment = TextAlignmentOptions.Center;
            m_confirmPillText.color = RetroTerminalVisuals.Coral;
            m_confirmPillObj.SetActive(false);

            // Toast message (also visible outside build mode briefly)
            m_toastObj = new GameObject("BuildToast", typeof(RectTransform), typeof(Image));
            m_toastObj.transform.SetParent(canvasObj.transform, false);
            RectTransform tRt = m_toastObj.GetComponent<RectTransform>();
            tRt.anchorMin = new Vector2(0.5f, 1f);
            tRt.anchorMax = new Vector2(0.5f, 1f);
            tRt.pivot = new Vector2(0.5f, 1f);
            tRt.anchoredPosition = new Vector2(0f, -40f);
            tRt.sizeDelta = new Vector2(420f, 46f);
            Image tBg = m_toastObj.GetComponent<Image>();
            tBg.sprite = RetroTerminalVisuals.RoundedBadgeSprite;
            tBg.type = Image.Type.Sliced;
            tBg.color = new Color(0.06f, 0.09f, 0.11f, 0.90f);

            GameObject ttObj = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            ttObj.transform.SetParent(m_toastObj.transform, false);
            RectTransform ttRt = ttObj.GetComponent<RectTransform>();
            ttRt.anchorMin = Vector2.zero;
            ttRt.anchorMax = Vector2.one;
            ttRt.offsetMin = Vector2.zero;
            ttRt.offsetMax = Vector2.zero;
            m_toastText = ttObj.GetComponent<TextMeshProUGUI>();
            m_toastText.fontSize = 20f;
            m_toastText.fontStyle = FontStyles.Bold;
            m_toastText.alignment = TextAlignmentOptions.Center;
            m_toastObj.SetActive(false);
        }

        private void RefreshBuildHud()
        {
            if (m_chipBgImages != null)
            {
                for (int i = 0; i < m_chipBgImages.Length; i++)
                {
                    bool selected = i == m_selectedBlueprintIndex;
                    m_chipBgImages[i].color = selected ? RetroTerminalVisuals.Amber : RetroTerminalVisuals.TileSurface;
                    if (m_chipLabels != null && i < m_chipLabels.Length)
                    {
                        m_chipLabels[i].color = selected ? RetroTerminalVisuals.DarkInk : RetroTerminalVisuals.CreamInk;
                    }
                }
            }

            if (m_statusBadgeText != null)
            {
                m_statusBadgeText.text = m_placementStatus;
                m_statusBadgeText.color = m_hasValidPlacement ? RetroTerminalVisuals.MintGreen : RetroTerminalVisuals.Amber;
            }

            if (m_confirmPillObj != null && m_confirmPillText != null)
            {
                bool showConfirm = m_pendingDemolishTarget != null;
                m_confirmPillObj.SetActive(showConfirm);
                if (showConfirm)
                {
                    int refund = m_pendingDemolishTarget.CalculateDemolitionRefund();
                    string ok = InputDeviceTracker.GetConfirmGlyph();
                    string no = InputDeviceTracker.GetBackGlyph();
                    m_confirmPillText.text = $"REMOVE {m_pendingDemolishTarget.DisplayLabel} (+{refund})\n[{ok}] YES   [{no}] NO";
                }
            }
        }

        private void HandleInputDeviceChanged(InputDeviceKind _)
        {
            RefreshControlsHint();
        }

        private void RefreshControlsHint()
        {
            if (m_controlsHintText == null) return;
            switch (InputDeviceTracker.ActiveDevice)
            {
                case InputDeviceKind.PlayStationGamepad:
                    m_controlsHintText.text = "[L1/R1] UNIT   [Square] ROTATE   [Cross] BUILD   [Triangle] REMOVE   [Circle] EXIT";
                    break;
                case InputDeviceKind.XboxGamepad:
                    m_controlsHintText.text = "[LB/RB] UNIT   [X] ROTATE   [A] BUILD   [Y] REMOVE   [B] EXIT";
                    break;
                default:
                    m_controlsHintText.text = "[Scroll] UNIT   [R] ROTATE   [LMB] BUILD   [X] REMOVE   [B] EXIT";
                    break;
            }
        }

        private void ShowToast(string message, Color color)
        {
            if (m_toastObj == null || m_toastText == null) return;
            m_toastText.text = message;
            m_toastText.color = color;
            m_toastObj.SetActive(true);
            m_toastHideTime = Time.unscaledTime + 2.2f;
        }

#if UNITY_EDITOR
        /// <summary>Konfigurasi katalog blueprint &amp; prefab oleh Editor scene builder.</summary>
        public void EditorConfigure(
            FacilityDefinitionSO[] buildableDefinitions,
            FacilityDefinitionSO largeDrillDefinition,
            UpgradeTrackSO individualUpgradeTrack,
            GameObject standardDrillPrefab,
            GameObject largeDrillPrefab,
            GameObject turretFallbackPrefab = null)
        {
            m_buildableDefinitions = buildableDefinitions;
            m_largeDrillDefinition = largeDrillDefinition;
            m_individualUpgradeTrack = individualUpgradeTrack;
            m_standardDrillPrefab = standardDrillPrefab;
            m_largeDrillPrefab = largeDrillPrefab;
            m_turretFallbackPrefab = turretFallbackPrefab;
        }
#endif
    }
}
