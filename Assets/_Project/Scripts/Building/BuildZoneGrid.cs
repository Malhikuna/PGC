using System.Collections.Generic;
using SpaceDorr.Core;
using TMPro;
using UnityEngine;

namespace SpaceDorr.Building
{
    /// <summary>
    /// Mengelola satu grid bangunan (W x H cell) pada Expansion Zone:
    /// konversi posisi dunia <-> cell, validasi penempatan, batas slot Mining Facility,
    /// reservasi ekspansi konversi Standard -> Large, serta status buka/kunci zona.
    /// </summary>
    public class BuildZoneGrid : MonoBehaviour
    {
        private static readonly int s_propBaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int s_propColor = Shader.PropertyToID("_Color");

        private static readonly Vector2Int[] s_expansionOffsets =
        {
            new Vector2Int(0, 0),
            new Vector2Int(-1, 0),
            new Vector2Int(0, -1),
            new Vector2Int(-1, -1)
        };

        [Header("Konfigurasi Zona")]
        [SerializeField] private ExpansionZoneConfigSO m_config;
        [SerializeField] private float m_cellSize = 2.5f;
        [SerializeField] private bool m_isUnlocked;

        [Header("Visual & Anchor")]
        [SerializeField] private GameObject m_lockedBarrierRoot;
        [SerializeField] private Transform m_excavationAnchor;
        [SerializeField] private Renderer m_floorRenderer;
        [SerializeField] private TMP_Text m_worldLabel;

        [Header("Warna Status Lantai")]
        [SerializeField] private Color m_unlockedFloorColor = new Color(0.22f, 0.27f, 0.33f);
        [SerializeField] private Color m_lockedFloorColor = new Color(0.19f, 0.16f, 0.14f);

        private PlacedFacility[,] m_occupancy;
        private readonly List<PlacedFacility> m_facilities = new List<PlacedFacility>();
        private MaterialPropertyBlock m_floorPropBlock;

        // Thin grid overlay saat Build Mode aktif
        private GameObject m_gridOverlayObj;
        private Mesh m_gridOverlayMesh;
        private Material m_gridOverlayMat;

        public ExpansionZoneConfigSO Config => m_config;
        public string ZoneId => m_config != null ? m_config.ZoneId : gameObject.name;
        public string DisplayName => m_config != null ? m_config.DisplayName : gameObject.name;
        public Vector2Int GridDimensions => m_config != null ? m_config.GridDimensions : new Vector2Int(6, 6);
        public int MaxMiningFacilitySlots => m_config != null ? m_config.MaxMiningFacilitySlots : 2;
        public float CellSize => m_cellSize;
        public bool IsUnlocked => m_isUnlocked;
        public Transform ExcavationAnchor => m_excavationAnchor != null ? m_excavationAnchor : transform;
        public IReadOnlyList<PlacedFacility> Facilities => m_facilities;

        public int CurrentMiningFacilityCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < m_facilities.Count; i++)
                {
                    PlacedFacility pf = m_facilities[i];
                    if (pf != null && pf.Definition != null && pf.Definition.Category == FacilityCategory.Mining)
                    {
                        count++;
                    }
                }
                return count;
            }
        }

        private void Awake()
        {
            m_floorPropBlock = new MaterialPropertyBlock();
            m_isUnlocked = m_config != null && m_config.StartsUnlocked;
            EnsureOccupancyAllocated();
            RegisterPrePlacedChildren();
            RefreshZoneVisuals();
        }

        private void OnDestroy()
        {
            if (m_gridOverlayMesh != null) Destroy(m_gridOverlayMesh);
            if (m_gridOverlayMat != null) Destroy(m_gridOverlayMat);
        }

        private void EnsureOccupancyAllocated()
        {
            Vector2Int dims = GridDimensions;
            int w = Mathf.Max(1, dims.x);
            int h = Mathf.Max(1, dims.y);
            if (m_occupancy == null || m_occupancy.GetLength(0) != w || m_occupancy.GetLength(1) != h)
            {
                m_occupancy = new PlacedFacility[w, h];
            }
        }

        private void RegisterPrePlacedChildren()
        {
            PlacedFacility[] existing = FindObjectsByType<PlacedFacility>(FindObjectsSortMode.None);
            for (int i = 0; i < existing.Length; i++)
            {
                PlacedFacility pf = existing[i];
                if (pf != null && pf.OwnerZone == this && !m_facilities.Contains(pf))
                {
                    RegisterFacility(pf);
                }
            }
        }

        /// <summary>Menghitung ukuran footprint setelah rotasi 90° per langkah.</summary>
        public static Vector2Int GetRotatedSize(Vector2Int baseSize, int rotationSteps)
        {
            int steps = ((rotationSteps % 4) + 4) % 4;
            return (steps % 2 == 1) ? new Vector2Int(baseSize.y, baseSize.x) : baseSize;
        }

        /// <summary>Mengubah posisi dunia menjadi koordinat cell asal (x, y) pada grid zona ini.</summary>
        public Vector2Int WorldToCell(Vector3 worldPos)
        {
            Vector2Int dims = GridDimensions;
            Vector3 local = transform.InverseTransformPoint(worldPos);
            float halfW = dims.x * m_cellSize * 0.5f;
            float halfH = dims.y * m_cellSize * 0.5f;
            int cx = Mathf.FloorToInt((local.x + halfW) / m_cellSize);
            int cy = Mathf.FloorToInt((local.z + halfH) / m_cellSize);
            return new Vector2Int(cx, cy);
        }

        /// <summary>Menghitung titik tengah dunia pada permukaan zona untuk footprint (origin, size).</summary>
        public Vector3 CellToWorldCenter(Vector2Int origin, Vector2Int size)
        {
            Vector2Int dims = GridDimensions;
            float halfW = dims.x * m_cellSize * 0.5f;
            float halfH = dims.y * m_cellSize * 0.5f;
            float localX = -halfW + (origin.x + size.x * 0.5f) * m_cellSize;
            float localZ = -halfH + (origin.y + size.y * 0.5f) * m_cellSize;
            return transform.TransformPoint(new Vector3(localX, 0f, localZ));
        }

        /// <summary>Memeriksa apakah footprint (origin, size) berada dalam batas grid zona.</summary>
        public bool IsInBounds(Vector2Int origin, Vector2Int size)
        {
            Vector2Int dims = GridDimensions;
            return origin.x >= 0
                && origin.y >= 0
                && origin.x + size.x <= dims.x
                && origin.y + size.y <= dims.y;
        }

        /// <summary>Memvalidasi apakah fasilitas dapat dibangun pada cell origin dengan rotasi tertentu.</summary>
        public bool CanPlace(FacilityDefinitionSO def, Vector2Int origin, int rotationSteps, out string reason)
        {
            EnsureOccupancyAllocated();

            if (!m_isUnlocked)
            {
                reason = "LOCKED";
                return false;
            }
            if (def == null)
            {
                reason = "INVALID";
                return false;
            }

            Vector2Int rotSize = GetRotatedSize(def.FootprintSize, rotationSteps);
            if (!IsInBounds(origin, rotSize))
            {
                reason = "OUT OF BOUNDS";
                return false;
            }

            for (int x = origin.x; x < origin.x + rotSize.x; x++)
            {
                for (int y = origin.y; y < origin.y + rotSize.y; y++)
                {
                    if (m_occupancy[x, y] != null)
                    {
                        reason = "OCCUPIED";
                        return false;
                    }
                }
            }

            if (def.Category == FacilityCategory.Mining && CurrentMiningFacilityCount >= MaxMiningFacilitySlots)
            {
                reason = "SLOT FULL";
                return false;
            }

            reason = "OK";
            return true;
        }

        /// <summary>
        /// Mencari posisi origin ekspansi (mis. 1x1 -> 2x2) di sekitar fasilitas existing.
        /// Cell dianggap valid jika di dalam batas grid dan kosong atau ditempati oleh existing sendiri.
        /// </summary>
        public bool TryFindExpansionFootprint(
            PlacedFacility existing,
            Vector2Int targetSize,
            out Vector2Int expandedOrigin,
            out string reason)
        {
            EnsureOccupancyAllocated();
            expandedOrigin = existing != null ? existing.GridOrigin : Vector2Int.zero;

            if (existing == null)
            {
                reason = "INVALID";
                return false;
            }
            if (!m_isUnlocked)
            {
                reason = "LOCKED";
                return false;
            }

            for (int i = 0; i < s_expansionOffsets.Length; i++)
            {
                Vector2Int candidate = existing.GridOrigin + s_expansionOffsets[i];
                if (!IsInBounds(candidate, targetSize)) continue;

                bool blocked = false;
                for (int x = candidate.x; x < candidate.x + targetSize.x && !blocked; x++)
                {
                    for (int y = candidate.y; y < candidate.y + targetSize.y; y++)
                    {
                        PlacedFacility occupant = m_occupancy[x, y];
                        if (occupant != null && occupant != existing)
                        {
                            blocked = true;
                            break;
                        }
                    }
                }

                if (!blocked)
                {
                    expandedOrigin = candidate;
                    reason = "OK";
                    return true;
                }
            }

            reason = "NO 2x2 SPACE";
            return false;
        }

        /// <summary>Mendaftarkan fasilitas ke cell grid zona ini.</summary>
        public void RegisterFacility(PlacedFacility fac)
        {
            if (fac == null) return;
            EnsureOccupancyAllocated();

            if (!m_facilities.Contains(fac))
            {
                m_facilities.Add(fac);
            }

            FillCells(fac.GridOrigin, fac.OccupiedSize, fac);
        }

        /// <summary>Melepas seluruh cell yang ditempati fasilitas secara instan (Instant Grid Release).</summary>
        public void UnregisterFacility(PlacedFacility fac)
        {
            if (fac == null) return;
            EnsureOccupancyAllocated();

            ClearOccupancyFor(fac);
            m_facilities.Remove(fac);
        }

        /// <summary>Mereservasi area ekspansi 2x2 sementara selama konversi berjalan.</summary>
        public void ReserveExpansionCells(PlacedFacility fac, Vector2Int expandedOrigin, Vector2Int expandedSize)
        {
            if (fac == null) return;
            EnsureOccupancyAllocated();
            ClearOccupancyFor(fac);
            FillCells(expandedOrigin, expandedSize, fac);
        }

        /// <summary>Mengembalikan reservasi grid ke footprint awal saat konversi dibatalkan.</summary>
        public void ReleaseExtraExpansionCells(PlacedFacility fac)
        {
            if (fac == null) return;
            EnsureOccupancyAllocated();
            ClearOccupancyFor(fac);
            FillCells(fac.GridOrigin, fac.OccupiedSize, fac);
        }

        /// <summary>Membuka Expansion Zone setelah Automated Excavation selesai.</summary>
        public void UnlockZone()
        {
            if (m_isUnlocked) return;
            m_isUnlocked = true;
            RefreshZoneVisuals();
            SetGridOverlayVisible(GridBuildingManager.IsBuildModeActive);
            GameEvents.RaiseZoneUnlocked(ZoneId);
        }

        /// <summary>Menampilkan atau menyembunyikan garis kotak grid tipis pada zona yang sudah terbuka.</summary>
        public void SetGridOverlayVisible(bool visible)
        {
            bool shouldShow = visible && m_isUnlocked;
            if (shouldShow && m_gridOverlayObj == null)
            {
                BuildGridOverlay();
            }
            if (m_gridOverlayObj != null)
            {
                m_gridOverlayObj.SetActive(shouldShow);
            }
        }

        private void BuildGridOverlay()
        {
            Vector2Int dims = GridDimensions;
            int w = Mathf.Max(1, dims.x);
            int h = Mathf.Max(1, dims.y);
            float totalW = w * m_cellSize;
            float totalH = h * m_cellSize;
            float halfW = totalW * 0.5f;
            float halfH = totalH * 0.5f;
            float halfLine = 0.016f; // ~3.2 cm garis tipis halus

            int lineCount = (w + 1) + (h + 1);
            Vector3[] verts = new Vector3[lineCount * 4];
            int[] tris = new int[lineCount * 6];
            int vi = 0;
            int ti = 0;

            // Garis vertikal sepanjang sumbu Z
            for (int x = 0; x <= w; x++)
            {
                float px = -halfW + x * m_cellSize;
                AddGridQuad(verts, tris, ref vi, ref ti, px - halfLine, px + halfLine, -halfH, halfH);
            }
            // Garis horizontal sepanjang sumbu X
            for (int y = 0; y <= h; y++)
            {
                float pz = -halfH + y * m_cellSize;
                AddGridQuad(verts, tris, ref vi, ref ti, -halfW, halfW, pz - halfLine, pz + halfLine);
            }

            m_gridOverlayMesh = new Mesh { name = $"GridLines_{ZoneId}" };
            m_gridOverlayMesh.vertices = verts;
            m_gridOverlayMesh.triangles = tris;
            m_gridOverlayMesh.RecalculateBounds();

            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            m_gridOverlayMat = new Material(shader);
            Color lineCol = new Color(0.55f, 0.92f, 0.98f, 0.18f);
            if (m_gridOverlayMat.HasProperty("_Surface"))
            {
                m_gridOverlayMat.SetFloat("_Surface", 1f);
                m_gridOverlayMat.SetFloat("_Blend", 0f);
                m_gridOverlayMat.SetOverrideTag("RenderType", "Transparent");
                m_gridOverlayMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                m_gridOverlayMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                m_gridOverlayMat.SetInt("_SrcBlendAlpha", (int)UnityEngine.Rendering.BlendMode.One);
                m_gridOverlayMat.SetInt("_DstBlendAlpha", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                m_gridOverlayMat.SetInt("_ZWrite", 0);
                m_gridOverlayMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m_gridOverlayMat.renderQueue = 2990;
            }
            m_gridOverlayMat.SetColor(s_propBaseColor, lineCol);
            m_gridOverlayMat.SetColor(s_propColor, lineCol);

            m_gridOverlayObj = new GameObject("ZoneGridLines", typeof(MeshFilter), typeof(MeshRenderer));
            m_gridOverlayObj.transform.SetParent(transform, false);
            m_gridOverlayObj.transform.localPosition = new Vector3(0f, 0.025f, 0f);
            m_gridOverlayObj.transform.localRotation = Quaternion.identity;
            m_gridOverlayObj.layer = 2; // Ignore Raycast

            m_gridOverlayObj.GetComponent<MeshFilter>().sharedMesh = m_gridOverlayMesh;
            MeshRenderer mr = m_gridOverlayObj.GetComponent<MeshRenderer>();
            mr.sharedMaterial = m_gridOverlayMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }

        private static void AddGridQuad(Vector3[] verts, int[] tris, ref int vi, ref int ti, float x0, float x1, float z0, float z1)
        {
            verts[vi + 0] = new Vector3(x0, 0f, z0);
            verts[vi + 1] = new Vector3(x0, 0f, z1);
            verts[vi + 2] = new Vector3(x1, 0f, z1);
            verts[vi + 3] = new Vector3(x1, 0f, z0);

            tris[ti + 0] = vi + 0;
            tris[ti + 1] = vi + 1;
            tris[ti + 2] = vi + 2;
            tris[ti + 3] = vi + 0;
            tris[ti + 4] = vi + 2;
            tris[ti + 5] = vi + 3;

            vi += 4;
            ti += 6;
        }

        /// <summary>Memperbarui tampilan barrier, lantai, dan label zona.</summary>
        public void RefreshZoneVisuals()
        {
            if (m_lockedBarrierRoot != null)
            {
                m_lockedBarrierRoot.SetActive(!m_isUnlocked);
            }

            if (m_floorRenderer != null)
            {
                if (m_floorPropBlock == null) m_floorPropBlock = new MaterialPropertyBlock();
                Color col = m_isUnlocked ? m_unlockedFloorColor : m_lockedFloorColor;
                m_floorRenderer.GetPropertyBlock(m_floorPropBlock);
                m_floorPropBlock.SetColor(s_propBaseColor, col);
                m_floorPropBlock.SetColor(s_propColor, col);
                m_floorRenderer.SetPropertyBlock(m_floorPropBlock);
            }

            if (m_worldLabel != null)
            {
                string stateTag = m_isUnlocked ? "OPEN" : "LOCKED";
                m_worldLabel.text = $"{DisplayName}\n{stateTag}";
                m_worldLabel.color = m_isUnlocked
                    ? new Color(0.28f, 0.94f, 0.78f)
                    : new Color(1.0f, 0.72f, 0.24f);
            }
        }

        private void FillCells(Vector2Int origin, Vector2Int size, PlacedFacility fac)
        {
            Vector2Int dims = GridDimensions;
            int maxX = Mathf.Min(dims.x, origin.x + size.x);
            int maxY = Mathf.Min(dims.y, origin.y + size.y);
            int minX = Mathf.Max(0, origin.x);
            int minY = Mathf.Max(0, origin.y);

            for (int x = minX; x < maxX; x++)
            {
                for (int y = minY; y < maxY; y++)
                {
                    m_occupancy[x, y] = fac;
                }
            }
        }

        private void ClearOccupancyFor(PlacedFacility fac)
        {
            int w = m_occupancy.GetLength(0);
            int h = m_occupancy.GetLength(1);
            for (int x = 0; x < w; x++)
            {
                for (int y = 0; y < h; y++)
                {
                    if (m_occupancy[x, y] == fac)
                    {
                        m_occupancy[x, y] = null;
                    }
                }
            }
        }

#if UNITY_EDITOR
        /// <summary>Konfigurasi zona oleh Editor scene builder.</summary>
        public void EditorConfigure(
            ExpansionZoneConfigSO config,
            float cellSize,
            GameObject lockedBarrierRoot,
            Transform excavationAnchor,
            Renderer floorRenderer,
            TMP_Text worldLabel)
        {
            m_config = config;
            m_cellSize = cellSize;
            m_isUnlocked = config != null && config.StartsUnlocked;
            m_lockedBarrierRoot = lockedBarrierRoot;
            m_excavationAnchor = excavationAnchor;
            m_floorRenderer = floorRenderer;
            m_worldLabel = worldLabel;
            RefreshZoneVisuals();
        }
#endif
    }
}
