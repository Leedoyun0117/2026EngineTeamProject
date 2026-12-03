using System.Collections.Generic;
using LDY.Audio;
using LDY.Audio.Core;
using UnityEngine;

namespace HES.Script.Object {
    public class NormalButton : ButtonParent {
        [SerializeField] private List<GameObject> door;
        
        protected override void OnTriggerEnter2D(Collider2D other) {
            base.OnTriggerEnter2D(other);
            SfxPlayer.Play(SfxKey.ButtonPress);
            OpenDoor();
        }

        protected override void OnTriggerExit2D(Collider2D other) {
            base.OnTriggerExit2D(other);
            SfxPlayer.Play(SfxKey.ButtonPress);
        }

        private void OpenDoor() {
            foreach (var i in door) {
                i.SetActive(false);
            }
        }
    }
}