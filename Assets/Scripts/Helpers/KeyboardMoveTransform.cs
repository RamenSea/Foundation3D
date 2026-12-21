using System;
using RamenSea.Foundation3D.Extensions;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Helpers {
    public class KeyboardMoveTransform: MonoBehaviour {
        [SerializeField] private Transform moveTransform;
        [SerializeField] private float movePerSecond = 1f;
        
        private void Update() {
            var keyboard = Keyboard.current;
            if (this.moveTransform == null || keyboard == null) {
                return;
            }


            var wIsPressed = keyboard.wKey.isPressed;
            var aIsPressed = keyboard.aKey.isPressed;
            var sIsPressed = keyboard.sKey.isPressed;
            var dIsPressed = keyboard.dKey.isPressed;
            
            Vector2 moveVector = Vector2.zero;
            if (aIsPressed != dIsPressed) {
                moveVector.x = aIsPressed ? -1f : 1f;
            }
            if (wIsPressed != sIsPressed) {
                moveVector.y = wIsPressed ? 1f : -1f;
            }

            this.moveTransform.position = this.moveTransform.position + (moveVector * this.movePerSecond * Time.deltaTime).ToVector3();
        }
    }
}