#if FOUNDATION3D_INPUT_SYSTEM
using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using RamenSea.Foundation3D.Testing;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace RamenSea.Foundation3DTests.Testing
{
    public class SimulatedInputTests
    {
        private Gamepad _real;

        [TearDown]
        public void Clean()
        {
            PlayTest.Reset();
            if (_real != null)
            {
                InputSystem.RemoveDevice(_real);
                _real = null;
            }
        }

        [UnityTest]
        public IEnumerator EachChangeCounts()
        {
            using var input = new SimulatedInput();
            var keyboard = input.AddKeyboard();
            var gamepad = input.AddGamepad();
            var mouse = input.AddMouse();

            keyboard.Press(Key.W);
            keyboard.Press(Key.LeftShift);
            gamepad.LeftStick(new Vector2(0, 1));
            gamepad.RightStick(new Vector2(-1, 0));
            gamepad.Press(GamepadButton.North);
            gamepad.Press(GamepadButton.RightTrigger);
            mouse.Press(MouseButton.Right);
            mouse.Move(new Vector2(3, -2));
            yield return null;

            Assert.That(keyboard.device.wKey.isPressed && keyboard.device.leftShiftKey.isPressed, Is.True);
            Assert.That(gamepad.device.leftStick.ReadValue(), Is.EqualTo(new Vector2(0, 1)));
            Assert.That(gamepad.device.rightStick.ReadValue(), Is.EqualTo(new Vector2(-1, 0)));
            Assert.That(gamepad.device.buttonNorth.isPressed && gamepad.device.rightTrigger.isPressed, Is.True);
            Assert.That(mouse.device.rightButton.isPressed, Is.True);
            Assert.That(mouse.device.delta.ReadValue(), Is.EqualTo(new Vector2(3, -2)));

            keyboard.Release(Key.W);
            gamepad.Release(GamepadButton.RightTrigger);
            mouse.Release(MouseButton.Right);
            yield return null;

            Assert.That(keyboard.device.wKey.isPressed, Is.False);
            Assert.That(keyboard.device.leftShiftKey.isPressed, Is.True);
            Assert.That(gamepad.device.rightTrigger.isPressed, Is.False);
            Assert.That(gamepad.device.buttonNorth.isPressed, Is.True);
            Assert.That(mouse.device.rightButton.isPressed, Is.False);
            Assert.That(mouse.device.delta.ReadValue(), Is.EqualTo(Vector2.zero));
            Assert.That(mouse.device.position.ReadValue(), Is.EqualTo(new Vector2(3, -2)));
        }
        [UnityTest]
        public IEnumerator ControllersAreSeparate()
        {
            using var input = new SimulatedInput();
            var first = input.AddGamepad();
            var second = input.AddGamepad();

            second.Press(GamepadButton.South);
            yield return null;

            Assert.That(first.device.buttonSouth.isPressed, Is.False);
            Assert.That(second.device.buttonSouth.isPressed, Is.True);

            input.Unplug(second.device);
            // A real controller of this computer is also in the list, but it is off.
            Assert.That(Gamepad.all.Where(pad => pad.enabled), Is.EqualTo(new[] { first.device }));
            Assert.Throws<ArgumentException>(() => input.Unplug(second.device));
        }
        [Test]
        public void ResetEndsWhatATestLeft()
        {
            var settings = InputSystem.settings;
            var before = (settings.backgroundBehavior, InputSystem.devices.Count, Time.captureDeltaTime);
            new SimulatedInput().AddKeyboard();
            new FixedFrameTime(0.05f);

            PlayTest.Reset();
            PlayTest.Reset();

            Assert.That((settings.backgroundBehavior, InputSystem.devices.Count, Time.captureDeltaTime), Is.EqualTo(before));
        }
        [UnityTest]
        public IEnumerator ARealDeviceThatAPersonPlugsInIsOff()
        {
            var input = new SimulatedInput();
            _real = InputSystem.AddDevice<Gamepad>();
            yield return null;
            Assert.That(_real.enabled, Is.False);

            input.Dispose();
            yield return null;
            Assert.That(_real.enabled, Is.True);
        }
        [UnityTest]
        public IEnumerator DisposeSetsEverythingBack()
        {
            _real = InputSystem.AddDevice<Gamepad>();
            var settings = InputSystem.settings;
            var before = (settings.backgroundBehavior, settings.editorInputBehaviorInPlayMode, InputSystem.devices.Count);
            var input = new SimulatedInput();
            input.AddKeyboard();
            input.AddGamepad();
            yield return null;
            Assert.That(_real.enabled, Is.False);

            input.Dispose();
            input.Dispose();
            yield return null;

            Assert.That(_real.enabled, Is.True);
            Assert.That((settings.backgroundBehavior, settings.editorInputBehaviorInPlayMode, InputSystem.devices.Count),
                Is.EqualTo(before));
            Assert.Throws<ObjectDisposedException>(() => input.AddMouse());
        }
    }
}
#endif
