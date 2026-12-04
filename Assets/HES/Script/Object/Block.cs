using System;
using LDY.Audio;
using LDY.Audio.Core;
using UnityEngine;

namespace HES.Script.Object {
    public class Block : MonoBehaviour {
        [SerializeField] private bool isReal;
        private bool _isPressed;

        private void OnTriggerEnter2D(Collider2D other) {
            if (other.CompareTag("Player")) {
                SfxPlayer.Play(SfxKey.ButtonPress);
                _isPressed = !_isPressed;
                if (isReal)
                    OnPressReal?.Invoke(!_isPressed);
            }
        }

        public event Action<bool> OnPressReal;
    }
}