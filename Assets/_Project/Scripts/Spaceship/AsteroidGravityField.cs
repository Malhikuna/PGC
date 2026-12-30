using SpaceDorr.Core;
using UnityEngine;
using UnityEngine.Serialization;

namespace SpaceDorr.Spaceship
{
    /// <summary>
    /// Spherical Gravity Field for the High-Poly Asteroid / Moon in Space Dorr!.
    /// Automatically detects the asteroid's real world center and surface radius from its MeshRenderer bounds
    /// and provides gimbal-lock-free, NaN-safe radial up-axis alignment, orbital gravity pull,
    /// and spherical shell helpers for Player, Ally, Enemy spaceships, and Chase Camera.
    /// </summary>
    public class AsteroidGravityField : MonoBehaviour
    {
        public static AsteroidGravityField Instance { get; private set; }

        [Header("Asteroid Source & Geometry")]
        [Tooltip("Optional explicit reference to the asteroid root or mesh transform. Auto-detected if null.")]
        [FormerlySerializedAs("asteroidTransform")]
        [SerializeField] private Transform m_asteroidTransform;
        [Tooltip("Enable manual override of gravity center and surface radius.")]
        [FormerlySerializedAs("useCustomCenterAndRadius")]
        [SerializeField] private bool m_useCustomCenterAndRadius = false;
        [FormerlySerializedAs("customGravityCenter")]
        [SerializeField] private Vector3 m_customGravityCenter = new Vector3(58.7f, -215.2f, 12.0f);
        [FormerlySerializedAs("customSurfaceRadius")]
        [SerializeField] private float m_customSurfaceRadius = 200f;

        [Header("Spherical Gravity Tuning")]
        [Tooltip("Enable spherical gravity attraction and orientation alignment.")]
        [FormerlySerializedAs("gravityEnabled")]
        [SerializeField] private bool m_gravityEnabled = true;
        [Tooltip("Base radial gravity acceleration pulling ships gently toward the asteroid curvature (m/s^2).")]
        [FormerlySerializedAs("gravityPullStrength")]
        [SerializeField] private float m_gravityPullStrength = 6.5f;
        [Tooltip("Maximum altitude above the asteroid surface where gravity pull is felt.")]
        [FormerlySerializedAs("maxGravityInfluenceAltitude")]
        [SerializeField] private float m_maxGravityInfluenceAltitude = 280f;
        [Tooltip("Minimum safe altitude cushion above the asteroid surface radius.")]
        [FormerlySerializedAs("defaultMinSafeAltitude")]
        [SerializeField] private float m_defaultMinSafeAltitude = 14f;

        public Transform asteroidTransform { get => m_asteroidTransform; set => m_asteroidTransform = value; }
        public bool useCustomCenterAndRadius { get => m_useCustomCenterAndRadius; set => m_useCustomCenterAndRadius = value; }
        public Vector3 customGravityCenter { get => m_customGravityCenter; set => m_customGravityCenter = value; }
        public float customSurfaceRadius { get => m_customSurfaceRadius; set => m_customSurfaceRadius = value; }
        public bool gravityEnabled { get => m_gravityEnabled; set => m_gravityEnabled = value; }
        public float gravityPullStrength { get => m_gravityPullStrength; set => m_gravityPullStrength = value; }
        public float maxGravityInfluenceAltitude { get => m_maxGravityInfluenceAltitude; set => m_maxGravityInfluenceAltitude = value; }
        public float defaultMinSafeAltitude { get => m_defaultMinSafeAltitude; set => m_defaultMinSafeAltitude = value; }


        public Vector3 GravityCenter { get; private set; } = new Vector3(58.7f, -215.2f, 12.0f);
        public float SurfaceRadius { get; private set; } = 200f;
        public bool IsCalibrated { get; private set; } = false;
        public Collider AsteroidCollider { get; private set; }
        public int AsteroidLayer { get; private set; } = 8;

        private static readonly Collider[] OverlapBuffer = new Collider[8];

        public static AsteroidGravityField EnsureInScene()
        {
            if (Instance != null)
            {
                if (!Instance.IsCalibrated) Instance.CalibrateFromAsteroid();
                return Instance;
            }

            AsteroidGravityField existing = FindAnyObjectByType<AsteroidGravityField>();
            if (existing != null)
            {
                Instance = existing;
                existing.CalibrateFromAsteroid();
                return existing;
            }

            GameObject go = new GameObject("Asteroid_GravityField");
            AsteroidGravityField field = go.AddComponent<AsteroidGravityField>();
            field.CalibrateFromAsteroid();
            return field;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            CalibrateFromAsteroid();
        }

        private void Start()
        {
            if (!IsCalibrated)
            {
                CalibrateFromAsteroid();
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>
        /// Detects the asteroid mesh bounds at runtime so gravity center and radius
        /// always stay accurate even if the asteroid prefab is moved or scaled in the scene.
        /// </summary>
        public void CalibrateFromAsteroid()
        {
            if (useCustomCenterAndRadius)
            {
                GravityCenter = customGravityCenter;
                SurfaceRadius = Mathf.Max(10f, customSurfaceRadius);
                transform.position = GravityCenter;
                IsCalibrated = true;
                return;
            }

            MeshRenderer bestRenderer = null;
            float bestVolume = 0f;

            if (asteroidTransform != null)
            {
                MeshRenderer[] renderers = asteroidTransform.GetComponentsInChildren<MeshRenderer>(true);
                for (int i = 0; i < renderers.Length; i++)
                {
                    if (renderers[i] == null) continue;
                    Vector3 sz = renderers[i].bounds.size;
                    float vol = sz.x * sz.y * sz.z;
                    if (vol > bestVolume)
                    {
                        bestVolume = vol;
                        bestRenderer = renderers[i];
                    }
                }
            }

            if (bestRenderer == null)
            {
                MeshRenderer[] allRenderers = FindObjectsByType<MeshRenderer>();
                for (int i = 0; i < allRenderers.Length; i++)
                {
                    MeshRenderer mr = allRenderers[i];
                    if (mr == null) continue;

                    string n = mr.gameObject.name;
                    string rootName = mr.transform.root != null ? mr.transform.root.name : "";
                    bool looksLikeAsteroid =
                        rootName.Equals("fbx", System.StringComparison.OrdinalIgnoreCase) ||
                        rootName.IndexOf("asteroid", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                        n.IndexOf("asteroid", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                        (mr.transform.parent != null && mr.transform.parent.name.Equals("fbx", System.StringComparison.OrdinalIgnoreCase));

                    if (!looksLikeAsteroid) continue;

                    Vector3 sz = mr.bounds.size;
                    float vol = sz.x * sz.y * sz.z;
                    if (vol > bestVolume)
                    {
                        bestVolume = vol;
                        bestRenderer = mr;
                    }
                }
            }

            if (bestRenderer != null)
            {
                asteroidTransform = bestRenderer.transform;
                Bounds b = bestRenderer.bounds;
                GravityCenter = b.center;

                int resolvedLayer = LayerMask.NameToLayer("Asteroid");
                AsteroidLayer = resolvedLayer >= 0 ? resolvedLayer : bestRenderer.gameObject.layer;

                // Ensure a solid non-convex MeshCollider is always present on the asteroid geometry at runtime
                MeshFilter mf = bestRenderer.GetComponent<MeshFilter>();
                MeshCollider mc = bestRenderer.GetComponent<MeshCollider>();
                if (mc == null && mf != null && mf.sharedMesh != null)
                {
                    mc = bestRenderer.gameObject.AddComponent<MeshCollider>();
                    mc.sharedMesh = mf.sharedMesh;
                    mc.convex = false;
                    mc.isTrigger = false;
                }
                if (mc != null)
                {
                    mc.enabled = true;
                    AsteroidCollider = mc;
                }

                // Irregular asteroid mesh: average extent * 0.90 approximates mean rocky surface radius
                Vector3 ext = b.extents;
                float meanRadius = ((ext.x + ext.y + ext.z) / 3f) * 0.90f;

                // Keep surface radius safely below the Space Station & Hangar so docking never collides with the cushion
                Vector3 stationPos = GameManager.Instance != null ? GameManager.Instance.stationCenterPosition : new Vector3(0f, 4f, 0f);
                float distToStation = Vector3.Distance(GravityCenter, stationPos);
                if (distToStation > 30f)
                {
                    meanRadius = Mathf.Min(meanRadius, distToStation - 12f);
                }

                SurfaceRadius = Mathf.Max(20f, meanRadius);
                transform.position = GravityCenter;
                IsCalibrated = true;
                return;
            }

            // Fallback to known GamePlay asteroid coordinates if not yet found
            GravityCenter = customGravityCenter;
            SurfaceRadius = Mathf.Max(20f, customSurfaceRadius);
            transform.position = GravityCenter;
            IsCalibrated = true;
        }

        public static Vector3 GetGravityCenter()
        {
            if (Instance == null) return new Vector3(58.7f, -215.2f, 12.0f);
            if (!Instance.IsCalibrated) Instance.CalibrateFromAsteroid();
            return Instance.GravityCenter;
        }

        public static float GetSurfaceRadius()
        {
            if (Instance == null) return 200f;
            if (!Instance.IsCalibrated) Instance.CalibrateFromAsteroid();
            return Instance.SurfaceRadius;
        }

        /// <summary>
        /// Radial up axis pointing directly away from the asteroid center at worldPos.
        /// </summary>
        public static Vector3 GetUpAxis(Vector3 worldPos)
        {
            if (Instance == null || !Instance.gravityEnabled)
            {
                return Vector3.up;
            }

            if (!Instance.IsCalibrated) Instance.CalibrateFromAsteroid();

            Vector3 radial = worldPos - Instance.GravityCenter;
            float sqrMag = radial.sqrMagnitude;
            if (sqrMag < 0.0001f)
            {
                return Vector3.up;
            }
            return radial / Mathf.Sqrt(sqrMag);
        }

        public static Vector3 GetGravityDirection(Vector3 worldPos)
        {
            return -GetUpAxis(worldPos);
        }

        public static float GetAltitudeAboveSurface(Vector3 worldPos)
        {
            if (Instance == null) return 100f;
            if (!Instance.IsCalibrated) Instance.CalibrateFromAsteroid();
            return Vector3.Distance(worldPos, Instance.GravityCenter) - Instance.SurfaceRadius;
        }

        /// <summary>
        /// Incrementally aligns a quaternion's up vector toward the asteroid's radial up vector
        /// using Quaternion.FromToRotation. Clamps dot product to prevent NaN and handles 180-degree flips safely.
        /// </summary>
        public static Quaternion ComputeGravityAlignment(Quaternion currentAlignment, Vector3 worldPos, float maxDegreesDelta = -1f)
        {
            Vector3 fromUp = currentAlignment * Vector3.up;
            Vector3 toUp = GetUpAxis(worldPos);

            float dot = Mathf.Clamp(Vector3.Dot(fromUp, toUp), -1f, 1f);
            float angleDeg = Mathf.Acos(dot) * Mathf.Rad2Deg;

            if (angleDeg < 0.001f)
            {
                return currentAlignment;
            }

            Quaternion deltaRot;
            if (dot < -0.9998f)
            {
                // Antiparallel 180-degree edge case: rotate around current local right axis
                Vector3 fallbackAxis = currentAlignment * Vector3.right;
                if (fallbackAxis.sqrMagnitude < 0.0001f) fallbackAxis = Vector3.right;
                float step = (maxDegreesDelta > 0f) ? Mathf.Min(180f, maxDegreesDelta) : 180f;
                deltaRot = Quaternion.AngleAxis(step, fallbackAxis.normalized);
            }
            else
            {
                deltaRot = Quaternion.FromToRotation(fromUp, toUp);
                if (maxDegreesDelta > 0f && angleDeg > maxDegreesDelta)
                {
                    deltaRot = Quaternion.Slerp(Quaternion.identity, deltaRot, maxDegreesDelta / angleDeg);
                }
            }

            Quaternion result = deltaRot * currentAlignment;
            return result.normalized;
        }

        /// <summary>
        /// Computes gentle radial gravity velocity pull toward the asteroid center.
        /// Smoothly tapers off with altitude so high-orbit maneuvers feel crisp and controllable.
        /// </summary>
        public static Vector3 GetRadialGravityVelocityDelta(Vector3 worldPos, float dt, float strengthMultiplier = 1f)
        {
            if (Instance == null || !Instance.gravityEnabled || dt <= 0f)
            {
                return Vector3.zero;
            }

            float altitude = GetAltitudeAboveSurface(worldPos);
            if (altitude > Instance.maxGravityInfluenceAltitude)
            {
                return Vector3.zero;
            }

            float falloff = 1f - Mathf.Clamp01(altitude / Mathf.Max(1f, Instance.maxGravityInfluenceAltitude));
            float pull = Instance.gravityPullStrength * strengthMultiplier * Mathf.Lerp(0.30f, 1.0f, falloff);
            return GetGravityDirection(worldPos) * (pull * dt);
        }

        /// <summary>
        /// Returns true if the given collider belongs to the solid asteroid mesh.
        /// </summary>
        public static bool IsAsteroidCollider(Collider col)
        {
            if (col == null) return false;

            if (Instance != null)
            {
                if (Instance.AsteroidCollider != null && col == Instance.AsteroidCollider)
                {
                    return true;
                }
                if (Instance.asteroidTransform != null &&
                    (col.transform == Instance.asteroidTransform || col.transform.IsChildOf(Instance.asteroidTransform.root)))
                {
                    return true;
                }
            }

            int asteroidLayer = LayerMask.NameToLayer("Asteroid");
            if (asteroidLayer >= 0 && col.gameObject.layer == asteroidLayer)
            {
                return true;
            }

            string rootName = col.transform.root != null ? col.transform.root.name : "";
            return rootName.Equals("fbx", System.StringComparison.OrdinalIgnoreCase) ||
                   rootName.IndexOf("asteroid", System.StringComparison.OrdinalIgnoreCase) >= 0;
        }

        /// <summary>
        /// Tunnel-proof swept collision test against the asteroid MeshCollider.
        /// Safe at high boost speeds (72+ m/s) without skipping thin rock ridges.
        /// </summary>
        public static bool CheckAsteroidImpact(Vector3 fromPos, Vector3 toPos, float shipRadius, out Vector3 impactPoint, out Vector3 impactNormal)
        {
            impactPoint = toPos;
            impactNormal = GetUpAxis(toPos);

            if (Instance == null)
            {
                EnsureInScene();
            }

            int layerMask = ~0;
            if (Instance != null && Instance.AsteroidCollider != null)
            {
                layerMask = 1 << Instance.AsteroidCollider.gameObject.layer;
            }
            else
            {
                int astLayer = LayerMask.NameToLayer("Asteroid");
                if (astLayer >= 0) layerMask = 1 << astLayer;
            }

            Vector3 delta = toPos - fromPos;
            float dist = delta.magnitude;

            if (dist > 0.0001f)
            {
                Vector3 dir = delta / dist;
                if (Physics.SphereCast(fromPos, shipRadius, dir, out RaycastHit hit, dist, layerMask, QueryTriggerInteraction.Ignore))
                {
                    if (IsAsteroidCollider(hit.collider))
                    {
                        impactPoint = hit.point;
                        impactNormal = hit.normal.sqrMagnitude > 0.001f ? hit.normal : GetUpAxis(hit.point);
                        return true;
                    }
                }
            }

            // Secondary overlap check in case the ship is already touching the rock mesh
            int count = Physics.OverlapSphereNonAlloc(toPos, shipRadius * 0.85f, OverlapBuffer, layerMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (IsAsteroidCollider(OverlapBuffer[i]))
                {
                    impactPoint = toPos;
                    impactNormal = GetUpAxis(toPos);
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Softly keeps an orbiting craft above the asteroid's rocky surface shell.
        /// </summary>
        public static Vector3 EnforceMinAltitude(Vector3 worldPos, float minAltitude, out bool clamped, out Vector3 upAxis)
        {
            clamped = false;
            upAxis = GetUpAxis(worldPos);

            if (Instance == null || !Instance.gravityEnabled)
            {
                return worldPos;
            }

            float minRadius = Instance.SurfaceRadius + Mathf.Max(2f, minAltitude);
            Vector3 radial = worldPos - Instance.GravityCenter;
            float dist = radial.magnitude;

            if (dist < minRadius)
            {
                clamped = true;
                Vector3 dir = dist > 0.001f ? (radial / dist) : Vector3.up;
                upAxis = dir;
                return Instance.GravityCenter + dir * minRadius;
            }

            return worldPos;
        }

        /// <summary>
        /// Projects a point onto a curved spherical orbital shell around the asteroid,
        /// measured along great-circle arcs starting from the station's zenith position.
        /// </summary>
        public static Vector3 GetOrbitalShellPosition(Vector3 referenceZenithPos, float angleDeg, float arcDistanceMeters, float altitudeOffset)
        {
            if (Instance == null || !Instance.gravityEnabled)
            {
                float rad = angleDeg * Mathf.Deg2Rad;
                return referenceZenithPos + new Vector3(Mathf.Cos(rad) * arcDistanceMeters, altitudeOffset, Mathf.Sin(rad) * arcDistanceMeters);
            }

            if (!Instance.IsCalibrated) Instance.CalibrateFromAsteroid();

            Vector3 center = Instance.GravityCenter;
            Vector3 zenith = (referenceZenithPos - center).normalized;
            if (zenith.sqrMagnitude < 0.0001f) zenith = Vector3.up;

            // Build deterministic orthonormal tangent basis around zenith
            Vector3 refRight = Mathf.Abs(Vector3.Dot(zenith, Vector3.right)) < 0.9f ? Vector3.right : Vector3.forward;
            Vector3 tangentX = Vector3.Cross(zenith, refRight).normalized;
            Vector3 tangentZ = Vector3.Cross(zenith, tangentX).normalized;

            float angleRad = angleDeg * Mathf.Deg2Rad;
            Vector3 tangentDir = tangentX * Mathf.Cos(angleRad) + tangentZ * Mathf.Sin(angleRad);

            float baseRadius = Mathf.Max(Instance.SurfaceRadius + Instance.defaultMinSafeAltitude + 8f, Vector3.Distance(referenceZenithPos, center));
            float targetRadius = Mathf.Max(Instance.SurfaceRadius + Instance.defaultMinSafeAltitude + 10f, baseRadius + altitudeOffset);

            float arcAngleRad = arcDistanceMeters / Mathf.Max(50f, targetRadius);
            Vector3 orbitalDir = (zenith * Mathf.Cos(arcAngleRad) + tangentDir * Mathf.Sin(arcAngleRad)).normalized;

            return center + orbitalDir * targetRadius;
        }

        private void OnDrawGizmosSelected()
        {
            Vector3 c = IsCalibrated ? GravityCenter : customGravityCenter;
            float r = IsCalibrated ? SurfaceRadius : customSurfaceRadius;

            Gizmos.color = new Color(0.45f, 0.78f, 1.0f, 0.35f);
            Gizmos.DrawWireSphere(c, r);

            Gizmos.color = new Color(0.35f, 1.0f, 0.65f, 0.25f);
            Gizmos.DrawWireSphere(c, r + defaultMinSafeAltitude);
        }
    }
}
