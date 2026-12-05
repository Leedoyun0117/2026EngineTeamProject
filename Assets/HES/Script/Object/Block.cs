using System;
using LDY.Audio;
using LDY.Audio.Core;
using UnityEngine;

namespace HES.Script.Object {
    public class Block : MonoBehaviour {
        public bool isReal { get; set; }
        public bool _isPressed { get; private set; } = false;

        private void OnTriggerEnter2D(Collider2D collision)
        {
            if (collision.CompareTag("PushBlock"))
            {
                SfxPlayer.Play(SfxKey.ButtonPress);
                _isPressed = true;
            }
        }

        private void OnTriggerExit2D(Collider2D collision)
        {
            if (collision.CompareTag("PushBlock"))
            {
                SfxPlayer.Play(SfxKey.ButtonPress);
                _isPressed = false;
            }
        }

        public event Action<bool> OnPressReal;

        public bool GetIsReal() => isReal;
    }
}