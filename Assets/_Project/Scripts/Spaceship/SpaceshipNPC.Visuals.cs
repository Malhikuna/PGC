using UnityEngine;

namespace SpaceDorr.Spaceship
{
    /// <summary>
    /// Rig pencahayaan dan efek semburan mesin dinamis untuk <see cref="SpaceshipNPC"/>.
    /// </summary>
    public partial class SpaceshipNPC
    {
        /// <summary>
        /// Creates and configures the ship lighting rig.
        /// </summary>
        public void EnsureShipLightingRig()
        {
            if (!enableShipLighting) return;

            Transform existingRig = transform.Find("Spaceship_LightingRig");
            if (existingRig == null) existingRig = transform.Find("StarSparrow_LightingRig");

            if (existingRig != null)
            {
                existingRig.name = "Spaceship_LightingRig";
                lightingRigRoot = existingRig;
            }
            else
            {
                GameObject rigObj = new GameObject("Spaceship_LightingRig");
                rigObj.transform.SetParent(transform, false);
                rigObj.transform.localPosition = Vector3.zero;
                rigObj.transform.localRotation = Quaternion.identity;
                lightingRigRoot = rigObj.transform;
            }

            // 1. Top Key Light
            topKeyLight = GetOrCreateLight(
                "Hull_TopKeyLight",
                LightType.Point,
                new Vector3(0f, 5.5f, 0.5f),
                Quaternion.identity,
                new Color(0.92f, 0.96f, 1.0f),
                hullKeyLightIntensity,
                28f
            );

            // 2. Front Nose Fill Light
            frontRimLight = GetOrCreateLight(
                "Hull_FrontFillLight",
                LightType.Point,
                new Vector3(0f, 2.2f, 5.5f),
                Quaternion.identity,
                new Color(0.75f, 0.88f, 1.0f),
                hullRimLightIntensity * 1.1f,
                22f
            );

            // 3. Bottom Cyan Rim Light
            bottomRimLight = GetOrCreateLight(
                "Hull_BottomRimLight",
                LightType.Point,
                new Vector3(0f, -3.8f, -0.5f),
                Quaternion.identity,
                new Color(0.25f, 0.7f, 1.0f),
                hullRimLightIntensity,
                24f
            );

            // 4. Thruster Engine Glow Light
            thrusterLight = GetOrCreateLight(
                "Thruster_EngineGlow",
                LightType.Point,
                new Vector3(0f, -0.15f, -5.3f),
                Quaternion.identity,
                new Color(0.15f, 0.75f, 1.0f),
                thrusterBaseIntensity,
                18f
            );

            // 5. Dual Forward Headlights
            leftHeadlight = GetOrCreateLight(
                "Headlight_Left",
                LightType.Spot,
                new Vector3(-1.6f, -0.2f, 3.8f),
                Quaternion.Euler(4f, 0f, 0f),
                new Color(0.85f, 0.95f, 1.0f),
                20f,
                65f,
                55f
            );

            rightHeadlight = GetOrCreateLight(
                "Headlight_Right",
                LightType.Spot,
                new Vector3(1.6f, -0.2f, 3.8f),
                Quaternion.Euler(4f, 0f, 0f),
                new Color(0.85f, 0.95f, 1.0f),
                20f,
                65f,
                55f
            );

            EnsureThrusterFlames();
        }

        private Light GetOrCreateLight(string lightName, LightType type, Vector3 localPos, Quaternion localRot, Color color, float intensity, float range, float spotAngle = 45f)
        {
            Transform child = lightingRigRoot.Find(lightName);
            GameObject lightObj;
            if (child == null)
            {
                lightObj = new GameObject(lightName);
                lightObj.transform.SetParent(lightingRigRoot, false);
            }
            else
            {
                lightObj = child.gameObject;
            }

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
                new Vector3(0f, -0.28f, -4.85f),
                new Vector3(0.97f, -0.50f, -4.75f),
                new Vector3(-0.97f, -0.50f, -4.75f)
            };
            float[] nozzleScales = new float[] { 0.36f, 0.28f, 0.28f };

            thrusterFlames = new Transform[3];

            for (int i = 0; i < 3; i++)
            {
                string flameName = "Thruster_Plume_" + i;
                Transform existing = lightingRigRoot.Find(flameName);
                if (existing == null)
                {
                    GameObject sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    sphere.name = flameName;
                    sphere.transform.SetParent(lightingRigRoot, false);
                    Collider col = sphere.GetComponent<Collider>();
                    if (col != null)
                    {
                        if (Application.isPlaying) Destroy(col);
                        else DestroyImmediate(col);
                    }

                    Renderer rend = sphere.GetComponent<Renderer>();
                    if (rend != null)
                    {
                        Shader unlitShader = Shader.Find("Universal Render Pipeline/Unlit");
                        if (unlitShader == null) unlitShader = Shader.Find("Unlit/Color");
                        if (unlitShader != null)
                        {
                            Material flameMat = new Material(unlitShader);
                            flameMat.color = new Color(0.2f, 0.85f, 1.0f, 1.0f);
                            if (flameMat.HasProperty("_BaseColor"))
                                flameMat.SetColor("_BaseColor", new Color(0.25f, 0.9f, 1.0f, 1f));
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
                thrusterFlames[i] = existing;
            }
        }

        private void UpdateDynamicLightingAndThrusters(float dt)
        {
            if (topKeyLight != null) topKeyLight.intensity = hullKeyLightIntensity;
            if (bottomRimLight != null) bottomRimLight.intensity = hullRimLightIntensity;
            if (frontRimLight != null) frontRimLight.intensity = hullRimLightIntensity * 1.1f;

            float thrustFactor = (EnemySpaceship.ActiveEnemies.Count > 0) ? 0.88f : (0.65f + Mathf.Sin(Time.time * 2.5f + allyUnitIndex) * 0.2f);
            float flicker = 1f + Mathf.Sin(Time.time * 40f + allyUnitIndex * 3f) * 0.08f;

            if (thrusterLight != null)
            {
                thrusterLight.intensity = Mathf.Lerp(thrusterBaseIntensity, thrusterBoostIntensity, thrustFactor) * flicker;
                thrusterLight.color = Color.Lerp(new Color(0.15f, 0.65f, 1.0f), new Color(0.55f, 0.92f, 1.0f), thrustFactor);
            }

            if (thrusterFlames != null)
            {
                float[] baseScales = new float[] { 0.36f, 0.28f, 0.28f };
                for (int i = 0; i < thrusterFlames.Length; i++)
                {
                    if (thrusterFlames[i] == null) continue;
                    float s = baseScales[i] * Mathf.Lerp(0.65f, 1.35f, thrustFactor);
                    float lengthZ = s * Mathf.Lerp(1.4f, 4.2f, thrustFactor) * flicker;
                    thrusterFlames[i].localScale = new Vector3(s, s, lengthZ);
                }
            }
        }
    }
}
