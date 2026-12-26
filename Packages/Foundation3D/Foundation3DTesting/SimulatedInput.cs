#if FOUNDATION3D_INPUT_SYSTEM
using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace RamenSea.Foundation3D.Testing {
    /// <summary>
    /// Simulated input for tests. Its devices look like real ones to a game that uses the Input System, but
    /// UnityEngine.Input does not see them. The game sees a change in its next Update. While this exists, input also
    /// arrives when the game has no focus, as in an Editor without a window, and the real devices are off, so nobody
    /// can disturb a test. Dispose removes the simulated devices and sets all of this back. Only one can exist at a
    /// time.
    /// </summary>
    public sealed partial class SimulatedInput: IDisposable {
        [AutoStaticsCleanup] internal static SimulatedInput current { get; private set; }

        private readonly InputSettings settings;
        private readonly InputSettings.BackgroundBehavior backgroundBefore;
        private readonly InputSettings.EditorInputBehaviorInPlayMode editorBefore;
        private readonly HashSet<InputDevice> realDevices = new();
        private readonly List<InputDevice> devices = new();
        private bool isAdding;

        public SimulatedInput() {
            PlayTest.NeedNone(current);
            current = this;
            this.settings = InputSystem.settings;
            this.backgroundBefore = this.settings.backgroundBehavior;
            this.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            this.editorBefore = this.settings.editorInputBehaviorInPlayMode;
            this.settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            foreach (var device in InputSystem.devices.ToArray()) {
                this.TurnOff(device);
            }
            InputSystem.onDeviceChange += this.OnDeviceChange;
        }

        public SimulatedKeyboard AddKeyboard() => new(this.Add<Keyboard>());
        public SimulatedMouse AddMouse() => new(this.Add<Mouse>());
        /// <summary>
        /// Adds a controller. Each call adds one more, for games with several players.
        /// </summary>
        public SimulatedGamepad AddGamepad() => new(this.Add<Gamepad>());

        /// <summary>
        /// Removes a simulated device, as if a person unplugs it.
        /// </summary>
        public void Unplug(InputDevice device) {
            if (!this.devices.Remove(device)) {
                throw new ArgumentException($"{device} is not a device of this SimulatedInput.", nameof(device));
            }
            InputSystem.RemoveDevice(device);
        }

        public void Dispose() {
            if (current != this) {
                return;
            }
            current = null;
            InputSystem.onDeviceChange -= this.OnDeviceChange;
            this.devices.ForEach(InputSystem.RemoveDevice);
            this.devices.Clear();
            foreach (var device in this.realDevices.Where(device => device.added)) {
                InputSystem.EnableDevice(device);
            }
            this.settings.backgroundBehavior = this.backgroundBefore;
            this.settings.editorInputBehaviorInPlayMode = this.editorBefore;
        }

        private T Add<T>() where T: InputDevice {
            if (current != this) {
                throw new ObjectDisposedException(nameof(SimulatedInput));
            }
            this.isAdding = true;
            try {
                var device = InputSystem.AddDevice<T>();
                this.devices.Add(device);
                return device;
            } finally {
                this.isAdding = false;
            }
        }
        /// <summary>
        /// A person can plug in a real device, and the game can turn one on.
        /// </summary>
        private void OnDeviceChange(InputDevice device, InputDeviceChange change) {
            if (change is InputDeviceChange.Added or InputDeviceChange.Enabled && !this.isAdding &&
                !this.devices.Contains(device)) {
                this.TurnOff(device);
            }
        }
        private void TurnOff(InputDevice device) {
            if (device.enabled) {
                this.realDevices.Add(device);
                InputSystem.DisableDevice(device);
            }
        }
    }

    // Each device keeps its whole state and sends all of it with each change. So two changes in one frame both count.

    public sealed class SimulatedKeyboard {
        public Keyboard device { get; }
        private KeyboardState state;

        internal SimulatedKeyboard(Keyboard device) {
            this.device = device;
        }
        public void Press(Key key) => this.Set(key, true);
        public void Release(Key key) => this.Set(key, false);

        private void Set(Key key, bool isPressed) {
            this.state.Set(key, isPressed);
            InputSystem.QueueStateEvent(this.device, this.state);
        }
    }

    public sealed class SimulatedMouse {
        public Mouse device { get; }
        private MouseState state;

        internal SimulatedMouse(Mouse device) {
            this.device = device;
        }
        public void Press(MouseButton button) => this.Set(button, true);
        public void Release(MouseButton button) => this.Set(button, false);
        /// <summary>
        /// Moves the mouse.
        /// </summary>
        /// <param name="delta">In pixels, from the place where it is now</param>
        public void Move(Vector2 delta) {
            this.state.position += delta;
            this.state.delta = delta;
            InputSystem.QueueStateEvent(this.device, this.state);
            // The movement counts one time. The next change must not send it again.
            this.state.delta = Vector2.zero;
        }

        private void Set(MouseButton button, bool isPressed) {
            this.state = this.state.WithButton(button, isPressed);
            InputSystem.QueueStateEvent(this.device, this.state);
        }
    }

    public sealed class SimulatedGamepad {
        public Gamepad device { get; }
        private GamepadState state;

        internal SimulatedGamepad(Gamepad device) {
            this.device = device;
        }
        public void Press(GamepadButton button) => this.Set(button, true);
        public void Release(GamepadButton button) => this.Set(button, false);
        /// <param name="value">The length is 1 or less. Up is y = 1.</param>
        public void LeftStick(Vector2 value) {
            this.state.leftStick = value;
            this.Send();
        }
        /// <param name="value">The length is 1 or less. Up is y = 1.</param>
        public void RightStick(Vector2 value) {
            this.state.rightStick = value;
            this.Send();
        }

        private void Set(GamepadButton button, bool isPressed) {
            // The triggers are not in the bits of the buttons.
            switch (button) {
                case GamepadButton.LeftTrigger:
                    this.state.leftTrigger = isPressed ? 1 : 0;
                    break;
                case GamepadButton.RightTrigger:
                    this.state.rightTrigger = isPressed ? 1 : 0;
                    break;
                default:
                    this.state = this.state.WithButton(button, isPressed);
                    break;
            }
            this.Send();
        }
        private void Send() => InputSystem.QueueStateEvent(this.device, this.state);
    }
}
#endif
