

namespace SpaceDorr.Environment
{
    ﻿using System.Collections.Generic;
    using SpaceDorr.Core;
    using SpaceDorr.Spaceship;
    using UnityEngine;
    using UnityEngine.InputSystem;
    using SpaceDorr.Player;
    using SpaceDorr.UI;
    using UnityEngine.Serialization;

    /// <summary>
    /// Smart Environment interactive Power Terminal inside the Asteroid Bastion station.
    /// Detects player proximity, changes indicator light color (Cyan -> Gold), displays
    /// the [E] / [X] interaction prompt, and opens the PowerTerminalUI upgrade modal.
    /// </summary>
    public class PowerTerminal : MonoBehaviour
    {
        public static readonly List<PowerTerminal> ActiveTerminals = new List<PowerTerminal>();

        [Header("Interaction Settings")]
        [Tooltip("Distance in meters within which the player can interact with this terminal.")]
        [FormerlySerializedAs("interactionRadius")]
        [SerializeField] private float m_interactionRadius = 3.2f;
        [Tooltip("Prompt label shown when player is near this terminal.")]
        [FormerlySerializedAs("terminalLabel")]
        [SerializeField] private string m_terminalLabel = "POWER TERMINAL";

        [Header("Smart Indicator Light")]
        [FormerlySerializedAs("enableStatusLight")]
        [SerializeField] private bool m_enableStatusLight = false;
        [FormerlySerializedAs("statusLight")]
        [SerializeField] private Light m_statusLight;
        public Color standbyColor = new Color(0.0f, 0.78f, 1.0f, 1.0f);   // Calm Cyan
        public Color activeColor = new Color(1.0f, 0.72f, 0.0f, 1.0f);    // Modern Gold
        [FormerlySerializedAs("standbyIntensity")]
        [SerializeField] private float m_standbyIntensity = 3.5f;
        [FormerlySerializedAs("activeIntensity")]
        [SerializeField] private float m_activeIntensity = 7.5f;

        public float interactionRadius { get => m_interactionRadius; set => m_interactionRadius = value; }
        public string terminalLabel { get => m_terminalLabel; set => m_terminalLabel = value; }
        public bool enableStatusLight { get => m_enableStatusLight; set => m_enableStatusLight = value; }
        public Light statusLight { get => m_statusLight; set => m_statusLight = value; }
        public float standbyIntensity { get => m_standbyIntensity; set => m_standbyIntensity = value; }
        public float activeIntensity { get => m_activeIntensity; set => m_activeIntensity = value; }


        private bool isPlayerInRange = false;
        private Transform cachedPlayerTransform;

        private void OnEnable()
        {
            if (!ActiveTerminals.Contains(this))
            {
                ActiveTerminals.Add(this);
            }
        }

        private void OnDisable()
        {
            ActiveTerminals.Remove(this);
            if (isPlayerInRange)
            {
                isPlayerInRange = false;
                RefreshSharedPrompt();
            }
        }

        private void Start()
        {
            EnsureTriggerColliderAndLight();
        }

        private void Update()
        {
            if (!Application.isPlaying) return;

            GameManager gm = GameManager.Instance;
            SpaceshipController ship = SpaceshipController.Instance;

            bool canInteractNow = gm != null && !gm.IsGameOver && !gm.IsPaused && !gm.IsInDestructionSequence
                && (ship == null || !ship.isPiloting);

            if (!canInteractNow)
            {
                if (isPlayerInRange)
                {
                    isPlayerInRange = false;
                    RefreshSharedPrompt();
                }
                UpdateIndicatorLight(false);
                return;
            }

            if (cachedPlayerTransform == null)
            {
                if (ship != null && ship.characterPlayer != null)
                {
                    cachedPlayerTransform = ship.characterPlayer.transform;
                }
                else
                {
                    MovementInput mi = FindAnyObjectByType<MovementInput>();
                    if (mi != null) cachedPlayerTransform = mi.transform;
                }
            }

            bool nowInRange = false;
            if (cachedPlayerTransform != null)
            {
                float dist = Vector3.Distance(transform.position, cachedPlayerTransform.position);
                nowInRange = dist <= interactionRadius;
            }

            if (nowInRange != isPlayerInRange)
            {
                isPlayerInRange = nowInRange;
                RefreshSharedPrompt();
            }

            UpdateIndicatorLight(isPlayerInRange);

            // Open Power Terminal UI when pressing [E] (Keyboard) or [X / West] (Gamepad)
            if (isPlayerInRange && !gm.IsUpgradeMenuOpen)
            {
                bool interactPressed = false;
                if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
                {
                    interactPressed = true;
                }
                if (Gamepad.current != null && Gamepad.current.buttonWest.wasPressedThisFrame)
                {
                    interactPressed = true;
                }

                if (interactPressed)
                {
                    PowerTerminalUI.Open();
                }
            }
        }

        private void UpdateIndicatorLight(bool highlighted)
        {
            if (statusLight == null) return;
            if (!enableStatusLight)
            {
                statusLight.enabled = false;
                return;
            }
            statusLight.enabled = true;

            Color targetCol = highlighted ? activeColor : standbyColor;
            float pulse = highlighted ? (1.0f + 0.18f * Mathf.Sin(Time.time * 6f)) : 1.0f;
            float targetIntensity = (highlighted ? activeIntensity : standbyIntensity) * pulse;

            statusLight.color = Color.Lerp(statusLight.color, targetCol, Time.deltaTime * 8f);
            statusLight.intensity = Mathf.Lerp(statusLight.intensity, targetIntensity, Time.deltaTime * 8f);
        }

        private void EnsureTriggerColliderAndLight()
        {
            BoxCollider col = GetComponent<BoxCollider>();
            if (col == null)
            {
                col = gameObject.AddComponent<BoxCollider>();
                col.isTrigger = true;
                col.size = new Vector3(3.2f, 2.5f, 3.2f);
                col.center = new Vector3(0f, 1.2f, 0f);
            }

            if (statusLight == null)
            {
                Transform existingLight = transform.Find("Terminal_StatusLight");
                if (existingLight != null)
                {
                    statusLight = existingLight.GetComponent<Light>();
                }
                else
                {
                    GameObject lightObj = new GameObject("Terminal_StatusLight");
                    lightObj.transform.SetParent(transform, false);
                    lightObj.transform.localPosition = new Vector3(0f, 1.85f, 0.45f);
                    statusLight = lightObj.AddComponent<Light>();
                    statusLight.type = LightType.Point;
                    statusLight.range = 6.5f;
                    statusLight.color = standbyColor;
                    statusLight.intensity = enableStatusLight ? standbyIntensity : 0f;
                    statusLight.enabled = enableStatusLight;
                    statusLight.shadows = LightShadows.None;
                }
            }
        }

        private static void RefreshSharedPrompt()
        {
            bool anyInRange = false;
            string label = "POWER TERMINAL";

            for (int i = 0; i < ActiveTerminals.Count; i++)
            {
                if (ActiveTerminals[i] != null && ActiveTerminals[i].isPlayerInRange)
                {
                    anyInRange = true;
                    label = ActiveTerminals[i].terminalLabel;
                    break;
                }
            }

            PowerTerminalUI.SetPromptVisible(anyInRange, label);
        }

        /// <summary>
        /// Ensures at least one interactive Power Terminal exists in the station near the player's starting position.
        /// Can be repositioned freely in the Unity Scene View.
        /// </summary>
        public static PowerTerminal EnsurePowerTerminalInScene()
        {
            PowerTerminal existing = FindAnyObjectByType<PowerTerminal>();
            if (existing != null) return existing;

            Vector3 spawnPos = new Vector3(3.2f, 0f, 3.5f);
            Quaternion spawnRot = Quaternion.Euler(0f, 180f, 0f);

            MovementInput player = FindAnyObjectByType<MovementInput>();
            if (player != null)
            {
                Vector3 fwd = Vector3.ProjectOnPlane(player.transform.forward, Vector3.up);
                if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
                fwd.Normalize();
                Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized;

                spawnPos = player.transform.position + fwd * 3.0f + right * 2.0f;

                // Snap to station floor cleanly
                if (Physics.Raycast(spawnPos + Vector3.up * 2.5f, Vector3.down, out RaycastHit hit, 8f, ~0, QueryTriggerInteraction.Ignore))
                {
                    spawnPos = hit.point;
                }

                Vector3 lookToPlayer = Vector3.ProjectOnPlane(player.transform.position - spawnPos, Vector3.up);
                if (lookToPlayer.sqrMagnitude > 0.01f)
                {
                    spawnRot = Quaternion.LookRotation(lookToPlayer.normalized, Vector3.up);
                }
            }

            GameObject consoleObj = CreateConsoleVisualObject();
            consoleObj.name = "PowerTerminal_Console";
            consoleObj.transform.position = spawnPos;
            consoleObj.transform.rotation = spawnRot;

            PowerTerminal terminal = consoleObj.AddComponent<PowerTerminal>();
            terminal.EnsureTriggerColliderAndLight();
            return terminal;
        }

        private static GameObject CreateConsoleVisualObject()
        {
            GameObject root = new GameObject("PowerTerminal_Console");

    #if UNITY_EDITOR
            GameObject consolePrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/ThirdParty/Creepy_Cat/3D Scifi Kit Starter Kit/_Prefabs/Walls/Wall_Console_01_Half.prefab"
            );
            if (consolePrefab != null)
            {
                GameObject visual = (GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(consolePrefab);
                visual.name = "Console_Mesh";
                visual.transform.SetParent(root.transform, false);
                visual.transform.localPosition = Vector3.zero;
                visual.transform.localRotation = Quaternion.identity;
                visual.transform.localScale = Vector3.one * 0.65f;
                return root;
            }
    #endif

            // Runtime / fallback sci-fi pedestal console
            GameObject baseStand = GameObject.CreatePrimitive(PrimitiveType.Cube);
            baseStand.name = "Pedestal_Base";
            baseStand.transform.SetParent(root.transform, false);
            baseStand.transform.localPosition = new Vector3(0f, 0.55f, 0f);
            baseStand.transform.localScale = new Vector3(1.1f, 1.1f, 0.7f);

            GameObject screen = GameObject.CreatePrimitive(PrimitiveType.Cube);
            screen.name = "Holo_Screen";
            screen.transform.SetParent(root.transform, false);
            screen.transform.localPosition = new Vector3(0f, 1.32f, 0.08f);
            screen.transform.localRotation = Quaternion.Euler(-22f, 0f, 0f);
            screen.transform.localScale = new Vector3(0.95f, 0.55f, 0.08f);

            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit != null)
            {
                Material bodyMat = new Material(urpLit);
                bodyMat.color = new Color(0.14f, 0.18f, 0.24f);
                bodyMat.SetFloat("_Metallic", 0.6f);
                bodyMat.SetFloat("_Smoothness", 0.55f);
                baseStand.GetComponent<Renderer>().sharedMaterial = bodyMat;

                Material screenMat = new Material(urpLit);
                screenMat.color = new Color(0.02f, 0.35f, 0.48f);
                screenMat.EnableKeyword("_EMISSION");
                screenMat.SetColor("_EmissionColor", new Color(0.0f, 0.85f, 1.2f));
                screen.GetComponent<Renderer>().sharedMaterial = screenMat;
            }

            return root;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1.0f, 0.72f, 0.0f, 0.35f);
            Gizmos.DrawWireSphere(transform.position, interactionRadius);
        }
    }
}
