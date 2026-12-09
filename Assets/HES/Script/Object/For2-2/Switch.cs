using System;
using LDY.Audio;
using LDY.Audio.Core;
using UnityEngine;

namespace HES.Script.Object.For2_2 {
    public class Switch : MonoBehaviour, ISwitch {
        private void OnTriggerEnter2D(Collider2D other) {
            if (!other.CompareTag("Player")) return;
            SfxPlayer.Play(SfxKey.LeverSwitch);
            Onpress?.Invoke();
        }

        public event Action Onpress;
    }
}