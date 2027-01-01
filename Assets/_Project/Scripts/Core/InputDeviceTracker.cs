using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;

namespace SpaceDorr.Core
{
    public enum InputDeviceKind
    {
        KeyboardMouse,
        XboxGamepad,
        PlayStationGamepad
    }

    /// <summary>
    /// Pelacak perangkat input aktif (Keyboard/Mouse, Xbox Gamepad, PlayStation Gamepad)
    /// agar seluruh prompt UI otomatis menampilkan tombol sesuai perangkat terakhir yang digunakan.
    /// </summary>
    public static class InputDeviceTracker
    {
        public static InputDeviceKind ActiveDevice { get; private set; } = InputDeviceKind.KeyboardMouse;
        public static bool IsGamepadActive => ActiveDevice != InputDeviceKind.KeyboardMouse;

        public static event Action<InputDeviceKind> OnDeviceChanged;

        private static Gamepad s_lastActiveGamepad;
        private static int s_lastPolledFrame = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            ActiveDevice = InputDeviceKind.KeyboardMouse;
            OnDeviceChanged = null;
            s_lastActiveGamepad = null;
            s_lastPolledFrame = -1;
        }

        /// <summary>
        /// Mengembalikan gamepad aktif terakhir, atau Gamepad.current, atau gamepad pertama di Gamepad.all.
        /// </summary>
        public static Gamepad GetActiveGamepad()
        {
            if (s_lastActiveGamepad != null && s_lastActiveGamepad.added)
            {
                return s_lastActiveGamepad;
            }
            if (Gamepad.current != null && Gamepad.current.added)
            {
                return Gamepad.current;
            }
            for (int i = 0; i < Gamepad.all.Count; i++)
            {
                if (Gamepad.all[i] != null && Gamepad.all[i].added)
                {
                    return Gamepad.all[i];
                }
            }
            return null;
        }

        /// <summary>
        /// Memeriksa aktivitas input terbaru (aman dipanggil dari banyak script; maksimal 1x per frame).
        /// </summary>
        public static void Poll()
        {
            int frame = Time.frameCount;
            if (s_lastPolledFrame == frame) return;
            s_lastPolledFrame = frame;

            // 1. Cek Gamepad terlebih dahulu jika ada input tombol/stick
            for (int i = 0; i < Gamepad.all.Count; i++)
            {
                Gamepad pad = Gamepad.all[i];
                if (pad == null || !pad.added) continue;

                if (HasGamepadActivity(pad))
                {
                    s_lastActiveGamepad = pad;
                    SetActiveDevice(ClassifyGamepad(pad));
                    return;
                }
            }

            // 2. Cek Keyboard & Mouse
            Keyboard kb = Keyboard.current;
            if (kb != null && kb.anyKey.wasPressedThisFrame)
            {
                SetActiveDevice(InputDeviceKind.KeyboardMouse);
                return;
            }

            Mouse mouse = Mouse.current;
            if (mouse != null)
            {
                bool mouseClicked = mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame;
                bool mouseMoved = mouse.delta.ReadValue().sqrMagnitude > 16f;
                if (mouseClicked || mouseMoved)
                {
                    SetActiveDevice(InputDeviceKind.KeyboardMouse);
                }
            }
        }

        private static bool HasGamepadActivity(Gamepad pad)
        {
            if (pad.buttonSouth.wasPressedThisFrame || pad.buttonEast.wasPressedThisFrame
                || pad.buttonWest.wasPressedThisFrame || pad.buttonNorth.wasPressedThisFrame
                || pad.leftShoulder.wasPressedThisFrame || pad.rightShoulder.wasPressedThisFrame
                || pad.startButton.wasPressedThisFrame || pad.selectButton.wasPressedThisFrame
                || pad.leftStickButton.wasPressedThisFrame || pad.rightStickButton.wasPressedThisFrame)
            {
                return true;
            }

            if (pad.leftTrigger.ReadValue() > 0.35f || pad.rightTrigger.ReadValue() > 0.35f)
            {
                return true;
            }

            if (pad.dpad.ReadValue().sqrMagnitude > 0.25f
                || pad.leftStick.ReadValue().sqrMagnitude > 0.0625f
                || pad.rightStick.ReadValue().sqrMagnitude > 0.0625f)
            {
                return true;
            }

            return false;
        }

        private static InputDeviceKind ClassifyGamepad(Gamepad pad)
        {
            if (pad is DualShockGamepad)
            {
                return InputDeviceKind.PlayStationGamepad;
            }

            string combined = $"{pad.name} {pad.layout} {pad.description.product} {pad.description.manufacturer}";
            if (ContainsIgnoreCase(combined, "DualSense")
                || ContainsIgnoreCase(combined, "DualShock")
                || ContainsIgnoreCase(combined, "PlayStation")
                || ContainsIgnoreCase(combined, "Sony")
                || ContainsIgnoreCase(combined, "PS4")
                || ContainsIgnoreCase(combined, "PS5")
                || ContainsIgnoreCase(combined, "Wireless Controller"))
            {
                return InputDeviceKind.PlayStationGamepad;
            }

            return InputDeviceKind.XboxGamepad;
        }

        private static bool ContainsIgnoreCase(string source, string term)
        {
            if (string.IsNullOrEmpty(source) || string.IsNullOrEmpty(term)) return false;
            return source.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static void SetActiveDevice(InputDeviceKind next)
        {
            if (ActiveDevice == next) return;
            ActiveDevice = next;
            OnDeviceChanged?.Invoke(next);
        }

        public static string GetInteractGlyph()
        {
            switch (ActiveDevice)
            {
                case InputDeviceKind.PlayStationGamepad: return "Square";
                case InputDeviceKind.XboxGamepad: return "X";
                default: return "E";
            }
        }

        public static string GetPrevTabGlyph()
        {
            switch (ActiveDevice)
            {
                case InputDeviceKind.PlayStationGamepad: return "L1";
                case InputDeviceKind.XboxGamepad: return "LB";
                default: return "Q";
            }
        }

        public static string GetNextTabGlyph()
        {
            switch (ActiveDevice)
            {
                case InputDeviceKind.PlayStationGamepad: return "R1";
                case InputDeviceKind.XboxGamepad: return "RB";
                default: return "E";
            }
        }

        public static string GetConsoleToggleGlyph()
        {
            switch (ActiveDevice)
            {
                case InputDeviceKind.PlayStationGamepad: return "Options";
                case InputDeviceKind.XboxGamepad: return "Start";
                default: return "Tab";
            }
        }

        public static string GetConfirmGlyph()
        {
            switch (ActiveDevice)
            {
                case InputDeviceKind.PlayStationGamepad: return "Cross";
                case InputDeviceKind.XboxGamepad: return "A";
                default: return "Click";
            }
        }

        public static string GetBackGlyph()
        {
            switch (ActiveDevice)
            {
                case InputDeviceKind.PlayStationGamepad: return "Circle";
                case InputDeviceKind.XboxGamepad: return "B";
                default: return "Esc";
            }
        }
    }
}
