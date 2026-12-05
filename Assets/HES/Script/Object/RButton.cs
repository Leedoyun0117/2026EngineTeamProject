using System;
using LDY.Audio;
using LDY.Audio.Core;
using UnityEngine;

namespace HES.Script.Object {
    public class RButton : ButtonParent {
        private LRDoor _door;

        private void Awake() {
            _door = GetComponentInParent<LRDoor>();
        }

        protected override void OnTriggerEnter2D(Collider2D other) {
            base.OnTriggerEnter2D(other);
            if (other.CompareTag("Player")) return;
            SfxPlayer.Play(SfxKey.ButtonPress);
            try {
                _door.Press(1);
            }
            catch (Exception e) {
                Debug.Log($"{e}");
            }
        }

        protected override void OnTriggerExit2D(Collider2D other) {
            base.OnTriggerExit2D(other);
            if (other.CompareTag("Player")) return;
            SfxPlayer.Play(SfxKey.ButtonPress);
            try {
                _door.UnPress(1);
            }
            catch (Exception e) {
                Debug.Log($"{e}");
            }
        }
    }
}