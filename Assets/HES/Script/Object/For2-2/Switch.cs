using System;
using LDY.Audio;
using LDY.Audio.Core;
using UnityEngine;

namespace HES.Script.Object.For2_2 {
    public class Switch : MonoBehaviour {
        public event Action Onpress;

        private bool _stop;

        private void OnTriggerEnter2D(Collider2D other) {
            if(_stop || !other.CompareTag("Player")) return;
            SfxPlayer.Play(SfxKey.LeverSwitch);
            Onpress?.Invoke();
            _stop = true;
        }
    }
}