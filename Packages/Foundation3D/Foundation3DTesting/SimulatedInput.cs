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
    /// UnityEngine.Input does not see them. The game sees a change in the next update of the Input System, by default
    /// before the next Update. The game can miss a button that is pressed and released before the same update. While
    /// this exists, input also arrives when the game has no focus, as in an Editor without a window, and the real
    /// devices are off, so nobody can disturb a test. Dispose removes the simulated devices and sets all of this back.
    /// Only one can exist at a time.
    /// </summary>
    public sealed partial class SimulatedInput: IDisposable {
        [AutoStaticsCleanup] internal static SimulatedInput current { get; private set; }

        private readonly InputSettings _settings;
        private readonly InputSettings.BackgroundBehavior _backgroundBefore;
        private readonly InputSettings.EditorInputBehaviorInPlayMode _editorBefore;
        private readonly HashSet<InputDevice> _realDevices = new();
        private readonly List<InputDevice> _devices = new();
        private bool _isAdding;

        public SimulatedInput() {
            PlayTest.NeedNone(current);
            current = this;
            this._settings = InputSystem.settings;
            this._backgroundBefore = this._settings.backgroundBehavior;
            this._settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            this._editorBefore = this._settings.editorInputBehaviorInPlayMode;
            this._settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            foreach (var device in InputSystem.devices.ToArray()) {
                this.TurnOff(device);
            }
            InputSystem.onDeviceChange += this.TurnOffRealDevice;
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
            if (!this._devices.Remove(device)) {
                throw new ArgumentException($"{device} is not a device of this SimulatedInput.", nameof(device));
            }
            InputSystem.RemoveDevice(device);
        }

        public void Dispose() {
            if (current != this) {
                return;
            }
            current = null;
            InputSystem.onDeviceChange -= this.TurnOffRealDevice;
            this._devices.ForEach(InputSystem.RemoveDevice);
            this._devices.Clear();
            foreach (var device in this._realDevices.Where(device => device.added)) {
                InputSystem.EnableDevice(device);
            }
            this._settings.backgroundBehavior = this._backgroundBefore;
            this._settings.editorInputBehaviorInPlayMode = this._editorBefore;
        }

        private T Add<T>() where T: InputDevice {
            if (current != this) {
                throw new ObjectDisposedException(nameof(SimulatedInput));
            }
            this._isAdding = true;
            try {
                var device = InputSystem.AddDevice<T>();
                this._devices.Add(device);
                return device;
            } finally {
                this._isAdding = false;
            }
        }
        private void TurnOffRealDevice(InputDevice device, InputDeviceChange change) {
            if (change is InputDeviceChange.Added or InputDeviceChange.Enabled && !this._isAdding &&
                !this._devices.Contains(device)) {
                this.TurnOff(device);
            }
        }
        private void TurnOff(InputDevice device) {
            if (device.enabled) {
                this._realDevices.Add(device);
                InputSystem.DisableDevice(device);
            }
        }
    }

    public sealed class SimulatedKeyboard {
        public Keyboard device { get; }
        private KeyboardState _state;

        internal SimulatedKeyboard(Keyboard device) {
            this.device = device;
        }
        public void Press(Key key) => this.Set(key, true);
        public void Release(Key key) => this.Set(key, false);

        private void Set(Key key, bool isPressed) {
            this._state.Set(key, isPressed);
            InputSystem.QueueStateEvent(this.device, this._state);
        }
    }

    public sealed class SimulatedMouse {
        public Mouse device { get; }
        private MouseState _state;

        internal SimulatedMouse(Mouse device) {
            this.device = device;
        }
        public void Press(MouseButton button) => this.Set(button, true);
        public void Release(MouseButton button) => this.Set(button, false);
        /// <param name="delta">In pixels, from the place where it is now</param>
        public void Move(Vector2 delta) {
            this._state.position += delta;
            this._state.delta = delta;
            InputSystem.QueueStateEvent(this.device, this._state);
            this._state.delta = Vector2.zero;
        }

        private void Set(MouseButton button, bool isPressed) {
            this._state = this._state.WithButton(button, isPressed);
            InputSystem.QueueStateEvent(this.device, this._state);
        }
    }

    public sealed class SimulatedGamepad {
        public Gamepad device { get; }
        private GamepadState _state;

        internal SimulatedGamepad(Gamepad device) {
            this.device = device;
        }
        public void Press(GamepadButton button) => this.Set(button, true);
        public void Release(GamepadButton button) => this.Set(button, false);
        /// <param name="value">The length is 1 or less. Up is y = 1.</param>
        public void LeftStick(Vector2 value) {
            this._state.leftStick = value;
            this.Send();
        }
        /// <param name="value">The length is 1 or less. Up is y = 1.</param>
        public void RightStick(Vector2 value) {
            this._state.rightStick = value;
            this.Send();
        }

        private void Set(GamepadButton button, bool isPressed) {
            switch (button) {
                case GamepadButton.LeftTrigger:
                    this._state.leftTrigger = isPressed ? 1 : 0;
                    break;
                case GamepadButton.RightTrigger:
                    this._state.rightTrigger = isPressed ? 1 : 0;
                    break;
                default:
                    this._state = this._state.WithButton(button, isPressed);
                    break;
            }
            this.Send();
        }
        private void Send() => InputSystem.QueueStateEvent(this.device, this._state);
    }
}
#endif
